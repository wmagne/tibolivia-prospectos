using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TiBolivia.Prospeccion.Data;
using TiBolivia.Prospeccion.Domain;

namespace TiBolivia.Prospeccion.Services;

public enum IntencionRespuesta { Otro, PideDemo, Pregunta, NoInteresa }

/// <summary>
/// Contesta solo, por correo, a la empresa que respondió una campaña: le agradece y le propone el paso siguiente
/// (llamada o demostración). La primera respuesta rápida es la que más negocios cierra, y hoy nadie lee la casilla
/// a tiempo. Lo que sigue lo hace una persona: el aviso al dueño sale aparte (AvisoInteresado).
/// </summary>
public class RespuestaAutomatica(AppDbContext db, IEnviadorEmail enviador, RenderizadorPlantillas renderizador,
    IOptionsMonitor<WhatsAppOptions> whatsApp, TimeProvider tiempo, ILogger<RespuestaAutomatica> log)
{
    public const string MarcaInteraccion = "Respuesta automática enviada";

    private static readonly string[] PalabrasDemo =
        ["demo", "demostraci", "reunión", "reunion", "reunirnos", "visita", "visitarnos", "llamar", "llámen", "llamen", "llámeme", "llameme",
         "agendar", "coordinar", "cotiza", "proforma", "precio", "costo", "cuánto", "cuanto", "tarifa", "diagnóstico", "diagnostico",
         "me interesa", "nos interesa", "interesado", "interesada", "más información", "mas informacion", "mas información", "más informacion", "más detalles", "mas detalles"];

    private static readonly string[] PalabrasNoInteresa =
        ["no me interesa", "no nos interesa", "no estamos interesados", "no estoy interesad", "no gracias", "no, gracias", "dar de baja",
         "darme de baja", "no deseo", "no deseamos", "no envíen", "no envien", "no me escriban", "no nos escriban", "eliminar mi correo", "spam"];

    private static readonly string[] FrasesContestador =
        ["gracias por escribirnos", "gracias por contactarnos", "gracias por tu mensaje", "gracias por su mensaje", "gracias por enviarnos",
         "gracias por ponerse en contacto", "le agradecemos por ponerse en contacto", "agradecerle por ponerse en contacto", "respuesta automática",
         "respuesta automatica", "nos pondremos en contacto", "miembro de nuestro equipo", "un funcionario se pondrá", "un funcionario se pondra",
         "lo antes posible", "hemos recibido su", "hemos recibido tu",
         // Saludos automáticos de WhatsApp Business: llegan segundos después de cualquier mensaje nuestro.
         "gracias por comunicarte", "gracias por comunicarse", "cómo podemos ayudarte", "como podemos ayudarte", "cómo podemos ayudarle",
         "como podemos ayudarle", "en qué podemos ayudar", "en que podemos ayudar", "bienvenid", "en seguida lo atendemos", "enseguida lo atendemos",
         "en breve le atenderemos", "en breve te atenderemos", "con quien tengo el gusto", "con quién tengo el gusto", "dejanos los siguientes datos",
         "déjanos los siguientes datos", "horario de atención", "horario de atencion", "horarios de atención", "horarios de atencion",
         "gracias por su preferencia", "estamos para servirte", "estamos para servirle", "atenderemos su mensaje", "atenderemos tu mensaje",
         "en breve le responderemos", "en breve te responderemos", "en un momento le atenderemos",
         // Bots de WhatsApp que piden datos para derivar o contestan cualquier cosa (vistos el 01/12/2026).
         "no pude identificar su mensaje", "para guiarle mejor", "para guiarte mejor", "catalogo virtual", "catálogo virtual",
         "así podremos derivarlo", "asi podremos derivarlo", "envíe su solicitud a", "envie su solicitud a",
         // Avisos de plataformas que llegan al número o al correo (en inglés): no son una empresa respondiendo, y el que
         // llegó el 01/12/2026 quedó como «interesado» por traer una pregunta.
         "continue setting up your account", "steps left to get started", "verify your email address", "confirm your email address",
         "this is an automated message", "do not reply to this email"];

    /// <summary>
    /// Respuestas que son un «no» aunque no lo digan con esas palabras: el botón «Ahora no» de la plantilla de WhatsApp
    /// llega como texto suelto. Se compara el mensaje entero: «ahora no puedo, llámeme el lunes» sí es interés.
    /// </summary>
    private static readonly string[] NoInteresaExacto = ["ahora no", "no", "no gracias", "no, gracias"];

    /// <summary>Saludo o contestador automático (correo o WhatsApp Business): no es una persona respondiendo.</summary>
    public static bool EsContestador(string? texto)
    {
        var t = FichaInteresado.Extracto(texto, 1500).ToLowerInvariant();
        return t.Length > 0 && FrasesContestador.Any(t.Contains);
    }

    // "podemos" contiene "demo" y "previsitar" contiene "visita": las palabras se buscan enteras (o como comienzo de palabra).
    private static bool ContienePalabra(string texto, string palabra) =>
        System.Text.RegularExpressions.Regex.IsMatch(texto, @"(?<![\p{L}])" + System.Text.RegularExpressions.Regex.Escape(palabra));

    /// <summary>Qué pide la empresa, mirando solo lo que escribió (no nuestro correo citado debajo) y el asunto.</summary>
    public static IntencionRespuesta Clasificar(string? texto, string? asunto)
    {
        var propio = FichaInteresado.Extracto(texto, 1500).ToLowerInvariant();
        if (PalabrasNoInteresa.Any(propio.Contains)) return IntencionRespuesta.NoInteresa;
        if (NoInteresaExacto.Contains(propio.Trim().TrimEnd('.', '!', ' '))) return IntencionRespuesta.NoInteresa;
        // Un contestador ("gracias por escribirnos, un asesor le responderá") no pide nada aunque hable de asistencia o precios.
        if (EsContestador(propio)) return IntencionRespuesta.Otro;
        // El botón "Diagnóstico gratuito" de los correos llega con ese asunto y el cuerpo vacío.
        var a = (asunto ?? "").ToLowerInvariant();
        if (PalabrasDemo.Any(w => ContienePalabra(propio, w)) || a.Contains("diagnóstico gratuito") || a.Contains("diagnostico gratuito")) return IntencionRespuesta.PideDemo;
        if (propio.Contains('?') || propio.Contains('¿')) return IntencionRespuesta.Pregunta;
        return IntencionRespuesta.Otro;
    }

    public static string PasoSiguiente(IntencionRespuesta i) => i switch
    {
        IntencionRespuesta.PideDemo => "PIDE DEMO O LLAMADA: llámelo hoy",
        IntencionRespuesta.Pregunta => "Hizo una pregunta: respóndale hoy",
        IntencionRespuesta.NoInteresa => "No le interesa: no insistir",
        _ => "Respondió: llámelo para ver si le interesa",
    };

    /// <summary>
    /// Envía la respuesta si corresponde. No contesta dos veces en 3 días (evita cruzarse con un contestador automático),
    /// ni a quien dijo que no le interesa, ni a un correo dado de baja.
    /// </summary>
    public async Task<bool> ResponderAsync(Prospecto p, string? asuntoOriginal, string? texto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(p.Email) || p.BajaEmail) return false;
        var intencion = Clasificar(texto, asuntoOriginal);
        if (intencion == IntencionRespuesta.NoInteresa) return false;
        var ahora = tiempo.GetUtcNow().UtcDateTime;
        var hace3Dias = ahora.AddDays(-3);
        if (await db.Interacciones.AnyAsync(i => i.ProspectoId == p.Id && i.Detalle.StartsWith(MarcaInteraccion) && i.Fecha >= hace3Dias, ct))
            return false;

        var campana = await db.Inscripciones.Where(i => i.ProspectoId == p.Id)
            .OrderByDescending(i => i.CreadoEn).Select(i => i.Campana.Nombre).FirstOrDefaultAsync(ct);
        var asunto = string.IsNullOrWhiteSpace(asuntoOriginal) ? $"TI Bolivia - {p.Empresa}"
            : asuntoOriginal.StartsWith("Re:", StringComparison.OrdinalIgnoreCase) ? asuntoOriginal : "Re: " + asuntoOriginal;
        var html = DisenoCorreo.Envolver(Cuerpo(p, intencion, campana, whatsApp.CurrentValue.NumeroComercial), renderizador.LinkBaja(p));

        var r = await enviador.EnviarAsync(new CorreoSaliente(p.Email!, p.NombreContacto, asunto, html, renderizador.LinkBaja(p), null), ct);
        db.Mensajes.Add(new Mensaje
        {
            ProspectoId = p.Id, Canal = Canal.Email, Direccion = DireccionMensaje.Saliente, Asunto = asunto, Cuerpo = html,
            Estado = r.Exito ? EstadoMensaje.Enviado : EstadoMensaje.Fallido, ProveedorId = r.ProveedorId, Error = r.Error, CreadoEn = ahora,
        });
        if (r.Exito)
            db.Interacciones.Add(new Interaccion { ProspectoId = p.Id, Tipo = TipoInteraccion.Sistema, Fecha = ahora,
                Detalle = $"{MarcaInteraccion} por correo ({PasoSiguiente(intencion)})." });
        await db.SaveChangesAsync(ct);
        if (!r.Exito) log.LogWarning("No se pudo enviar la respuesta automática a {Empresa}: {Error}", p.Empresa, r.Error);
        return r.Exito;
    }

    /// <summary>Texto corto y concreto: agradecer, un solo paso siguiente y a quién escribir. Sin vender de nuevo.</summary>
    public static string Cuerpo(Prospecto p, IntencionRespuesta intencion, string? campana, string? numeroComercial)
    {
        string E(string? s) => WebUtility.HtmlEncode(s ?? "");
        var saludo = string.IsNullOrWhiteSpace(p.NombreContacto) ? "Buen día:" : $"Buen día, {E(p.NombreContacto)}:";
        var tema = Tema(campana);
        var tel = Telefonos.Normalizar(numeroComercial);
        var wa = tel is null ? "" :
            $"<a href=\"https://wa.me/{tel}\" style=\"color:#00a884;font-weight:bold;\">WhatsApp +{tel[..3]} {tel[3..]}</a>";
        var cuerpo = intencion switch
        {
            IntencionRespuesta.PideDemo =>
                $"<p>Gracias por su respuesta. Con gusto le mostramos {tema} con los datos de {E(p.Empresa)}: son 20 a 30 minutos, " +
                "en sus oficinas o por videollamada, y sin costo.</p>" +
                "<p>Un asesor lo va a llamar para coordinar. Si prefiere, respóndanos con el <b>día y la hora</b> que le acomodan" +
                (wa.Length > 0 ? $" o escríbanos al {wa}." : ".") + "</p>",
            IntencionRespuesta.Pregunta =>
                "<p>Gracias por su consulta. Un asesor le va a responder hoy mismo con el detalle." +
                (wa.Length > 0 ? $" Si le resulta más cómodo, escríbanos al {wa} y lo atendemos por ahí." : "") + "</p>" +
                $"<p>Si nos indica un número y un horario, también lo llamamos para explicarle {tema} en pocos minutos.</p>",
            _ =>
                $"<p>Gracias por responder. Para no quitarle tiempo: ¿le parece si le mostramos en 15 minutos {tema} aplicado a {E(p.Empresa)}? " +
                "Es sin costo y sin compromiso.</p>" +
                "<p>Respóndanos con el <b>día y la hora</b> que le acomodan" +
                (wa.Length > 0 ? $", o escríbanos al {wa}." : ".") + "</p>",
        };
        return $"<p>{saludo}</p>{cuerpo}<p>Saludos cordiales,<br><b>Equipo comercial de TI Bolivia</b><br>Santa Cruz de la Sierra</p>";
    }

    /// <summary>De qué le hablamos, según la campaña que respondió.</summary>
    private static string Tema(string? campana)
    {
        var c = (campana ?? "").ToLowerInvariant();
        if (c.Contains("qr") || c.Contains("cobro")) return "cómo funciona el cobro con QR confirmado por el banco";
        if (c.Contains("siat") || c.Contains("factura")) return "cómo funciona la facturación en línea";
        if (c.Contains("delivery") || c.Contains("pedidos")) return "cómo sería su propia app de pedidos";
        if (c.Contains("hotel")) return "cómo funciona el sistema para hoteles";
        if (c.Contains("salud") || c.Contains("consultorio") || c.Contains("farmacia")) return "cómo funciona el sistema para su rubro";
        if (c.Contains("contable") || c.Contains("planilla")) return "cómo funciona el sistema de planillas";
        if (c.Contains("colegio")) return "cómo funciona el cobro de pensiones";
        if (c.Contains("transporte")) return "cómo funciona la venta de pasajes y encomiendas";
        if (c.Contains(" ia ") || c.Contains("con ia")) return "cómo funciona el asistente para su web";
        return "cómo le ayudaría nuestro sistema";
    }
}
