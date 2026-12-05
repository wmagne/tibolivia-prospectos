using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TiBolivia.Prospeccion.Data;
using TiBolivia.Prospeccion.Domain;
using TiBolivia.Prospeccion.Services;

namespace TiBolivia.Prospeccion.Webhooks;

/// <summary>
/// Webhook de WhatsApp Cloud API: recibe estados de entrega y mensajes entrantes.
/// Los mensajes entrantes se pasan al chatbot de TI Bolivia y su respuesta se devuelve por WhatsApp.
/// </summary>
public static class WhatsAppWebhook
{
    private static readonly string[] PalabrasBaja = ["baja", "stop", "no molestar", "no me escriban", "cancelar"];

    public static void MapWhatsAppWebhook(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/webhooks/whatsapp").AllowAnonymous().DisableAntiforgery();

        // Verificación inicial que hace Meta al registrar el webhook.
        grupo.MapGet("", (HttpRequest req, IOptionsSnapshot<WhatsAppOptions> o) =>
        {
            var q = req.Query;
            return q["hub.mode"] == "subscribe" && !string.IsNullOrEmpty(o.Value.VerifyToken) && q["hub.verify_token"] == o.Value.VerifyToken
                ? Results.Text(q["hub.challenge"].ToString())
                : Results.StatusCode(StatusCodes.Status403Forbidden);
        });

        grupo.MapPost("", async (HttpRequest req, IServiceProvider sp, IOptionsSnapshot<WhatsAppOptions> o, ILoggerFactory lf, CancellationToken ct) =>
        {
            var log = lf.CreateLogger("WhatsAppWebhook");
            using var lector = new StreamReader(req.Body, Encoding.UTF8);
            var cuerpo = await lector.ReadToEndAsync(ct);

            if (!FirmaValida(cuerpo, req.Headers["X-Hub-Signature-256"], o.Value.AppSecret))
            {
                log.LogWarning("Webhook de WhatsApp con firma inválida");
                return Results.Unauthorized();
            }

            try
            {
                await ProcesarAsync(cuerpo, sp, log, ct);
            }
            catch (Exception ex)
            {
                // Siempre responder 200 para que Meta no reintente indefinidamente; el error queda en el log.
                log.LogError(ex, "Error procesando webhook de WhatsApp");
            }
            return Results.Ok();
        });
    }

    internal static bool FirmaValida(string cuerpo, string? firma, string? appSecret)
    {
        if (string.IsNullOrEmpty(appSecret)) return true; // desarrollo: sin App Secret no se valida
        if (string.IsNullOrEmpty(firma) || !firma.StartsWith("sha256=")) return false;
        var esperado = HMACSHA256.HashData(Encoding.UTF8.GetBytes(appSecret), Encoding.UTF8.GetBytes(cuerpo));
        byte[] recibido;
        try { recibido = Convert.FromHexString(firma["sha256=".Length..]); }
        catch (FormatException) { return false; }
        return CryptographicOperations.FixedTimeEquals(esperado, recibido);
    }

    private static async Task ProcesarAsync(string cuerpo, IServiceProvider sp, ILogger log, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(cuerpo);
        if (!doc.RootElement.TryGetProperty("entry", out var entries)) return;

        var db = sp.GetRequiredService<AppDbContext>();
        foreach (var entry in entries.EnumerateArray())
        foreach (var change in entry.GetProperty("changes").EnumerateArray())
        {
            if (!change.TryGetProperty("value", out var value)) continue;

            if (value.TryGetProperty("statuses", out var estados))
                foreach (var s in estados.EnumerateArray())
                    await ActualizarEstadoAsync(db, s, log, ct);

            if (value.TryGetProperty("messages", out var mensajes))
                foreach (var m in mensajes.EnumerateArray())
                    await RecibirMensajeAsync(db, sp, m, log, ct);
        }
    }

    private static async Task ActualizarEstadoAsync(AppDbContext db, JsonElement s, ILogger log, CancellationToken ct)
    {
        var id = s.GetProperty("id").GetString();
        var mensaje = await db.Mensajes.FirstOrDefaultAsync(m => m.ProveedorId == id, ct);
        if (mensaje is null)
        {
            // Avisos al comercial y pruebas no se guardan como mensajes: sin esto no habría forma de saber si llegaron.
            var estado = s.TryGetProperty("status", out var st) ? st.GetString() : "?";
            var para = s.TryGetProperty("recipient_id", out var rc) ? rc.GetString() : "?";
            var fin = para is { Length: > 4 } ? para[^4..] : para;
            if (estado == "failed")
                log.LogWarning("WhatsApp: Meta no entregó un aviso a ...{Destino}: {Errores}", fin, s.TryGetProperty("errors", out var er) ? er.ToString() : "");
            else
                log.LogInformation("WhatsApp: aviso a ...{Destino} quedó {Estado}", fin, estado);
            return;
        }
        mensaje.Estado = s.GetProperty("status").GetString() switch
        {
            "delivered" => EstadoMensaje.Entregado,
            "read" => EstadoMensaje.Leido,
            "failed" => EstadoMensaje.Fallido,
            _ => mensaje.Estado,
        };
        if (mensaje.Estado == EstadoMensaje.Fallido && s.TryGetProperty("errors", out var errores))
            mensaje.Error = errores.ToString();
        await db.SaveChangesAsync(ct);
    }

    private static Task RecibirMensajeAsync(AppDbContext db, IServiceProvider sp, JsonElement m, ILogger log, CancellationToken ct) =>
        ProcesarEntranteAsync(db, sp, Telefonos.Normalizar(m.GetProperty("from").GetString())!, m.GetProperty("id").GetString(), ExtraerTexto(m), log, ct,
            desdeAnuncio: m.TryGetProperty("referral", out _));

    /// <summary>
    /// Procesa un mensaje entrante de cualquier proveedor: lo registra, atiende las bajas, pausa la secuencia
    /// y lo pasa al chatbot. Se usa desde el webhook de Meta y el de TextMeBot.
    /// </summary>
    internal static async Task ProcesarEntranteAsync(AppDbContext db, IServiceProvider sp, string telefono, string? wamid, string texto, ILogger log, CancellationToken ct,
        bool desdeAnuncio = false)
    {
        if (wamid is not null && await db.Mensajes.AnyAsync(x => x.ProveedorId == wamid, ct)) return; // el proveedor puede reenviar el mismo evento

        var prospecto = await db.Prospectos
            .Include(p => p.AsignadoA)
            .Include(p => p.Inscripciones).ThenInclude(i => i.Campana).ThenInclude(c => c.Servicio)
            .FirstOrDefaultAsync(p => p.Telefono == telefono, ct);

        if (sp.GetRequiredService<IOptionsMonitor<WhatsAppOptions>>().CurrentValue.NuevosYAnunciosLosAtiendeElCrm && (prospecto is null || desdeAnuncio))
        {
            if (prospecto is null)
            {
                prospecto = new Prospecto { Empresa = "(sin empresa)", Telefono = telefono, Origen = desdeAnuncio ? "WhatsApp (anuncio)" : "WhatsApp entrante",
                    ConsentimientoWhatsApp = true };
                db.Prospectos.Add(prospecto);
            }
            prospecto.Mensajes.Add(new Mensaje { Canal = Canal.WhatsApp, Direccion = DireccionMensaje.Entrante, Cuerpo = texto,
                Estado = EstadoMensaje.Recibido, ProveedorId = wamid });
            prospecto.Interacciones.Add(new Interaccion { Tipo = TipoInteraccion.Sistema,
                Detalle = (desdeAnuncio ? "Escribió desde un anuncio" : "Escribió por WhatsApp") + ": lo atiende la bandeja del CRM, aquí no se le contestó ni se avisó." });
            await db.SaveChangesAsync(ct);
            return;
        }

        if (prospecto is null)
        {
            // Alguien nuevo escribió por WhatsApp: se registra como prospecto (ya dio su consentimiento al escribir).
            prospecto = new Prospecto { Empresa = "(sin empresa)", Telefono = telefono, Origen = "WhatsApp entrante", ConsentimientoWhatsApp = true };
            db.Prospectos.Add(prospecto);
        }

        var ahora = DateTime.UtcNow;
        prospecto.UltimaRespuestaEn = ahora;
        prospecto.ActualizadoEn = ahora;
        prospecto.ConsentimientoWhatsApp = true;
        prospecto.Mensajes.Add(new Mensaje
        {
            Canal = Canal.WhatsApp, Direccion = DireccionMensaje.Entrante, Cuerpo = texto,
            Estado = EstadoMensaje.Recibido, ProveedorId = wamid,
        });

        var whatsApp = sp.GetRequiredService<IEnviadorWhatsApp>();

        if (PalabrasBaja.Any(b => texto.Trim().Equals(b, StringComparison.OrdinalIgnoreCase)))
        {
            prospecto.BajaWhatsApp = true;
            foreach (var i in prospecto.Inscripciones.Where(i => i.Estado == EstadoInscripcion.Activa))
            { i.Estado = EstadoInscripcion.Detenida; i.ProximoEnvio = null; }
            prospecto.Interacciones.Add(new Interaccion { Tipo = TipoInteraccion.Sistema, Detalle = "Solicitó no recibir más mensajes por WhatsApp." });
            await db.SaveChangesAsync(ct);
            await ResponderAsync(db, whatsApp, prospecto, "Entendido, no le enviaremos más mensajes. ¡Gracias!", ct);
            return;
        }

        if (texto.Trim().Equals("Ahora no", StringComparison.OrdinalIgnoreCase))
        {
            // Botón de la plantilla de presentación: no insistimos (protege la calidad del número ante Meta).
            prospecto.BajaWhatsApp = true;
            foreach (var i in prospecto.Inscripciones.Where(i => i.Estado == EstadoInscripcion.Activa))
            { i.Estado = EstadoInscripcion.Detenida; i.ProximoEnvio = null; }
            prospecto.Interacciones.Add(new Interaccion { Tipo = TipoInteraccion.Sistema, Detalle = "Respondió \"Ahora no\" a la presentación por WhatsApp." });
            await db.SaveChangesAsync(ct);
            await ResponderAsync(db, whatsApp, prospecto,
                "Entendido, gracias por responder. No le volveremos a escribir por aquí. Si más adelante lo necesita, estamos en tibolivia.com.", ct);
            return;
        }

        // El saludo automático de WhatsApp Business ("Gracias por comunicarte con…, ¿cómo podemos ayudarte?") llega a los
        // segundos de cada plantilla nuestra. No es interés: no se pausa la campaña, no se avisa al comercial y no se le
        // contesta (dos contestadores conversando solo gastan la calidad del número).
        // Además del texto, la hora: lo que llega menos de 90 segundos después de nuestra plantilla lo escribió una máquina.
        var ultimoNuestro = await db.Mensajes.Where(m => m.ProspectoId == prospecto.Id && m.Canal == Canal.WhatsApp
                && m.Direccion == DireccionMensaje.Saliente).OrderByDescending(m => m.CreadoEn).Select(m => (DateTime?)m.CreadoEn).FirstOrDefaultAsync(ct);
        var alInstante = ultimoNuestro is { } u && (ahora - u).TotalSeconds is >= 0 and < 90;
        if (alInstante || RespuestaAutomatica.EsContestador(texto))
        {
            prospecto.Interacciones.Add(new Interaccion { Tipo = TipoInteraccion.Sistema, Detalle = "Respuesta automática de WhatsApp: " + FichaInteresado.Extracto(texto, 200) });
            await db.SaveChangesAsync(ct);
            return;
        }

        // El prospecto respondió: se pausa la secuencia automática para que lo atienda una persona / el chatbot.
        Respuestas.Registrar(prospecto, ahora, RespuestaAutomatica.Clasificar(texto, null) == IntencionRespuesta.NoInteresa);
        await db.SaveChangesAsync(ct);

        // Un aviso por conversación, no uno por cada mensaje: solo el primero en 12 horas.
        var hace12h = ahora.AddHours(-12);
        if (await db.Mensajes.CountAsync(m => m.ProspectoId == prospecto.Id && m.Canal == Canal.WhatsApp
                && m.Direccion == DireccionMensaje.Entrante && m.CreadoEn >= hace12h, ct) <= 1)
            await sp.GetRequiredService<AvisoInteresado>().EnviarAsync(prospecto, "WhatsApp", null, texto, ct);

        var campana = prospecto.Inscripciones.OrderByDescending(i => i.CreadoEn).Select(i => i.Campana).FirstOrDefault();
        var chatbot = sp.GetRequiredService<IClienteChatbot>();
        var respuesta = await chatbot.ConsultarAsync(new SolicitudChatbot("whatsapp", telefono, texto,
            new ContextoChatbot(prospecto.Id, prospecto.Empresa, prospecto.NombreContacto, campana?.Nombre,
                campana?.Servicio?.Nombre, prospecto.AsignadoA?.NombreCompleto)), ct);

        if (respuesta is null)
        {
            await BienvenidaAsync(db, sp, whatsApp, prospecto, texto, ct);
            return;
        }
        if (respuesta.DerivarAHumano)
        {
            prospecto.Interacciones.Add(new Interaccion
            {
                Tipo = TipoInteraccion.Sistema,
                Detalle = "El chatbot derivó la conversación a un comercial. Último mensaje: " + texto,
            });
            await db.SaveChangesAsync(ct);
        }
        if (!string.IsNullOrWhiteSpace(respuesta.Respuesta))
            await ResponderAsync(db, whatsApp, prospecto, respuesta.Respuesta, ct);
        log.LogInformation("Mensaje de {Telefono} atendido por el chatbot", telefono);
    }

    /// <summary>
    /// Sin chatbot: responde una bienvenida (una vez por conversación de 24 h) y deja una tarea para que el comercial conteste.
    /// </summary>
    private static async Task BienvenidaAsync(AppDbContext db, IServiceProvider sp, IEnviadorWhatsApp whatsApp, Prospecto p, string texto, CancellationToken ct)
    {
        var desde = DateTime.UtcNow.AddHours(-24);
        var yaConversando = await db.Mensajes.AnyAsync(m => m.ProspectoId == p.Id && m.Canal == Canal.WhatsApp
            && m.Direccion == DireccionMensaje.Saliente && m.CreadoEn > desde, ct);
        p.ProximaAccion = $"Responder WhatsApp de {(p.Empresa == "(sin empresa)" ? "+" + p.Telefono : p.Empresa)}";
        p.FechaProximaAccion = DateTime.UtcNow;
        p.Interacciones.Add(new Interaccion { Tipo = TipoInteraccion.WhatsApp, Detalle = "Escribió por WhatsApp: " + texto });
        await db.SaveChangesAsync(ct);
        if (yaConversando) return;
        var bienvenida = sp.GetRequiredService<IOptionsSnapshot<WhatsAppOptions>>().Value.MensajeBienvenida;
        if (!string.IsNullOrWhiteSpace(bienvenida)) await ResponderAsync(db, whatsApp, p, bienvenida, ct);
    }

    private static async Task ResponderAsync(AppDbContext db, IEnviadorWhatsApp whatsApp, Prospecto p, string texto, CancellationToken ct)
    {
        var r = await whatsApp.EnviarTextoAsync(p.Telefono!, texto, ct);
        db.Mensajes.Add(new Mensaje
        {
            ProspectoId = p.Id, Canal = Canal.WhatsApp, Direccion = DireccionMensaje.Saliente, Cuerpo = texto,
            Estado = r.Exito ? EstadoMensaje.Enviado : EstadoMensaje.Fallido, ProveedorId = r.ProveedorId, Error = r.Error,
        });
        await db.SaveChangesAsync(ct);
    }

    private static string ExtraerTexto(JsonElement m) => m.GetProperty("type").GetString() switch
    {
        "text" => m.GetProperty("text").GetProperty("body").GetString() ?? "",
        "button" => m.GetProperty("button").GetProperty("text").GetString() ?? "",
        "interactive" when m.GetProperty("interactive").TryGetProperty("button_reply", out var br) => br.GetProperty("title").GetString() ?? "",
        "interactive" when m.GetProperty("interactive").TryGetProperty("list_reply", out var lr) => lr.GetProperty("title").GetString() ?? "",
        var tipo => $"[{tipo}]",
    };
}
