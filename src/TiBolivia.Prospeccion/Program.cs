using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TiBolivia.Prospeccion.Data;
using TiBolivia.Prospeccion.Domain;
using TiBolivia.Prospeccion.Services;
using TiBolivia.Prospeccion.Services.Sicoes;
using TiBolivia.Prospeccion.Webhooks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddIdentity<Usuario, IdentityRole>(o =>
    {
        o.Password.RequiredLength = 8;
        o.Password.RequireNonAlphanumeric = false;
        o.User.RequireUniqueEmail = true;
        o.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Cuenta/Login";
    o.AccessDeniedPath = "/Cuenta/AccesoDenegado";
});

builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/");
    o.Conventions.AllowAnonymousToPage("/Cuenta/Login");
    o.Conventions.AllowAnonymousToPage("/Baja");
    o.Conventions.AllowAnonymousToPage("/Privacidad");
    o.Conventions.AllowAnonymousToPage("/Error");
    // Configuración de campañas, plantillas, servicios y usuarios: solo administradores.
    foreach (var carpeta in new[] { "/Campanas", "/Plantillas", "/Servicios", "/Usuarios", "/Configuracion" })
        o.Conventions.AuthorizeFolder(carpeta, "Admin");
});
builder.Services.AddAuthorizationBuilder().AddPolicy("Admin", p => p.RequireRole(Roles.Admin));

builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.Configure<ImapOptions>(builder.Configuration.GetSection("Imap"));
builder.Services.Configure<WhatsAppOptions>(builder.Configuration.GetSection("WhatsApp"));
builder.Services.Configure<ChatbotOptions>(builder.Configuration.GetSection("Chatbot"));
builder.Services.Configure<CampanasOptions>(builder.Configuration.GetSection("Campanas"));
builder.Services.Configure<ReportesOptions>(builder.Configuration.GetSection("Reportes"));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<HorarioLaboral>();
builder.Services.AddSingleton<RenderizadorPlantillas>();
builder.Services.AddSingleton<IEnviadorEmail, EnviadorEmailSmtp>();
// Proveedor de WhatsApp parametrizable ("Meta" o "TextMeBot"), editable desde la pantalla WhatsApp sin reiniciar.
builder.Services.AddSingleton<AjustesGuardados>();
builder.Services.AddSingleton<IPostConfigureOptions<WhatsAppOptions>, AplicarAjustesGuardados>();
builder.Services.AddSingleton<IPostConfigureOptions<ChatbotOptions>, AplicarAjustesGuardados>();
builder.Services.AddHttpClient<EnviadorWhatsAppCloud>();
builder.Services.AddHttpClient<EnviadorWhatsAppTextMeBot>();
builder.Services.AddScoped<IEnviadorWhatsApp, EnviadorWhatsAppSegunProveedor>();
builder.Services.AddHttpClient<IClienteChatbot, ClienteChatbotHttp>();
builder.Services.AddHttpClient<DiagnosticoWhatsApp>();
builder.Services.AddHttpClient<ConfiguradorMeta>();
builder.Services.Configure<VerificacionCorreoOptions>(builder.Configuration.GetSection("VerificacionCorreo"));
builder.Services.AddSingleton<IConsultaDns, ConsultaDns>();
builder.Services.AddSingleton<ISondaSmtp, SondaSmtp>();
builder.Services.AddSingleton<IVerificadorCorreo, VerificadorCorreo>();
builder.Services.AddScoped<MotorCampanas>();
builder.Services.AddScoped<ServicioInscripciones>();
builder.Services.AddScoped<InscripcionAutomatica>();
builder.Services.AddScoped<ReporteDiario>();
builder.Services.AddScoped<LectorRespuestasEmail>();
builder.Services.AddScoped<AvisoInteresado>();
builder.Services.AddScoped<RespuestaAutomatica>();
builder.Services.AddScoped<ImportadorProspectos>();
// Módulo Alertas SICOES: tablas, servicios y proceso propios (ver Domain/Sicoes.cs).
builder.Services.Configure<SicoesOptions>(builder.Configuration.GetSection("Sicoes"));
builder.Services.AddScoped<ServicioSicoes>();
builder.Services.AddScoped<AvisosSicoes>();
builder.Services.AddHttpClient<FuenteSicoesUrl>();
if (builder.Configuration.GetValue("Campanas:WorkerHabilitado", true))
{
    builder.Services.AddHostedService<WorkerCampanas>();
    builder.Services.AddHostedService<WorkerRespuestasEmail>();
    builder.Services.AddHostedService<WorkerReporteDiario>();
    builder.Services.AddHostedService<WorkerSicoes>();
}

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

// En el servidor (Docker) las claves de sesión se guardan en un volumen: así los usuarios no pierden la sesión al reiniciar.
if (builder.Configuration["DataProtection:Ruta"] is { Length: > 0 } rutaClaves)
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(rutaClaves)).SetApplicationName("TiBolivia.Prospeccion");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await DatosIniciales.InicializarAsync(scope.ServiceProvider, app.Configuration);
    await app.Services.GetRequiredService<AjustesGuardados>().RecargarAsync();
}

// Vista previa del reporte diario (solo lectura): dotnet TiBolivia.Prospeccion.dll --reporte-html
if (args.Contains("--reporte-html"))
{
    using var scope = app.Services.CreateScope();
    Console.WriteLine(await scope.ServiceProvider.GetRequiredService<ReporteDiario>().ArmarAsync(Fechas.HoyBolivia, CancellationToken.None));
    return;
}

// Completa la conexión del número real: registro con PIN (generado y guardado cifrado) y webhook.
if (args.Contains("--meta-completar"))
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var ajustes = sp.GetRequiredService<AjustesGuardados>();
    var configurador = sp.GetRequiredService<ConfiguradorMeta>();
    var url = sp.GetRequiredService<IOptions<CampanasOptions>>().Value.UrlPublica.TrimEnd('/') + "/webhooks/whatsapp";
    async Task Paso(string nombre, Func<Task> accion)
    {
        try { await accion(); Console.WriteLine($"OK  {nombre}"); }
        catch (Exception ex) { Console.WriteLine($"ERR {nombre}: {ex.Message}"); }
    }
    var pin = ajustes.Obtener(ConfiguradorMeta.ClavePin);
    if (string.IsNullOrEmpty(pin))
    {
        pin = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        await ajustes.GuardarAsync(new Dictionary<string, string?> { [ConfiguradorMeta.ClavePin] = pin }, new HashSet<string> { ConfiguradorMeta.ClavePin });
        Console.WriteLine("PIN de verificación en dos pasos generado y guardado cifrado (visible en Configuración → Asistente Meta).");
    }
    await Paso("Registrar el número en la API (PIN guardado)", () => configurador.RegistrarNumeroAsync(pin, CancellationToken.None));
    await Paso("Suscribir la app a la cuenta de WhatsApp", () => configurador.SuscribirAppAsync(CancellationToken.None));
    await Paso($"Conectar el webhook ({url})", () => configurador.ConfigurarWebhookAsync(url, CancellationToken.None));
    return;
}

// Consulta de solo lectura para el diagnóstico del servidor: estado del número y de las plantillas en Meta.
// Envía a revisión de Meta las plantillas de WhatsApp del sistema que todavía no existen allá.
if (args.Contains("--crear-plantillas-meta"))
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var db = sp.GetRequiredService<AppDbContext>();
    var configurador = sp.GetRequiredService<ConfiguradorMeta>();
    var existentes = (await sp.GetRequiredService<DiagnosticoWhatsApp>().ListarPlantillasAsync(CancellationToken.None))
        .Select(t => (t.Nombre, t.Idioma)).ToHashSet();
    foreach (var p in await db.Plantillas.Where(p => p.Canal == Canal.WhatsApp && p.WhatsAppPlantillaMeta != null).ToListAsync())
    {
        if (existentes.Contains((p.WhatsAppPlantillaMeta!, p.WhatsAppIdioma ?? "es"))) continue;
        existentes.Add((p.WhatsAppPlantillaMeta!, p.WhatsAppIdioma ?? "es"));
        try { await configurador.CrearPlantillaAsync(p, CancellationToken.None); Console.WriteLine($"OK {p.WhatsAppPlantillaMeta}: enviada a revisión de Meta"); }
        catch (Exception ex) { Console.WriteLine($"ERR {p.WhatsAppPlantillaMeta}: {ex.Message}"); }
    }
    return;
}

// Envía a revisión de Meta la plantilla de los avisos SICOES, si todavía no existe allá.
if (args.Contains("--crear-plantilla-sicoes"))
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    try
    {
        var existe = (await sp.GetRequiredService<DiagnosticoWhatsApp>().ListarPlantillasAsync(CancellationToken.None))
            .FirstOrDefault(t => t.Nombre == ConfiguradorMeta.PlantillaAvisoSicoes && t.Idioma == "es");
        if (existe is not null) Console.WriteLine($"OK {ConfiguradorMeta.PlantillaAvisoSicoes}: ya existe en Meta ({existe.Estado})");
        else
        {
            await sp.GetRequiredService<ConfiguradorMeta>().CrearPlantillaUtilidadAsync(ConfiguradorMeta.PlantillaAvisoSicoes, "es",
                ConfiguradorMeta.TextoAvisoSicoes, ConfiguradorMeta.EjemplosAvisoSicoes, CancellationToken.None);
            Console.WriteLine($"OK {ConfiguradorMeta.PlantillaAvisoSicoes}: enviada a revisión de Meta");
        }
    }
    catch (Exception ex) { Console.WriteLine($"ERR {ConfiguradorMeta.PlantillaAvisoSicoes}: {ex.Message}"); }
    return;
}

// Borra en Meta la primera versión de la plantilla SICOES (reemplazada por tibolivia_aviso_sicoes). Solo esa.
if (args.Contains("--borrar-plantilla-sicoes-anterior"))
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var nombre = ConfiguradorMeta.PlantillaAvisoSicoesAnterior;
    try
    {
        var existe = (await sp.GetRequiredService<DiagnosticoWhatsApp>().ListarPlantillasAsync(CancellationToken.None)).Any(t => t.Nombre == nombre);
        if (!existe) Console.WriteLine($"OK {nombre}: no existe en Meta, nada que borrar");
        else
        {
            await sp.GetRequiredService<ConfiguradorMeta>().BorrarPlantillaSicoesAnteriorAsync(CancellationToken.None);
            Console.WriteLine($"OK {nombre}: borrada en Meta");
        }
    }
    catch (Exception ex) { Console.WriteLine($"ERR {nombre}: {ex.Message}"); }
    return;
}

// Manda UNA plantilla de prueba al primer celular autorizado de SICOES (el de gerencia), nunca a un prospecto:
// sirve para confirmar que Meta ya acepta envíos (por ejemplo, después de cargar la forma de pago).
if (args.Contains("--probar-whatsapp"))
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var destino = Telefonos.Normalizar(sp.GetRequiredService<IOptions<SicoesOptions>>().Value.WhatsAppPermitidos.FirstOrDefault());
    if (destino is null) { Console.WriteLine("ERR no hay celular autorizado en Sicoes:WhatsAppPermitidos"); return; }
    var r = await sp.GetRequiredService<IEnviadorWhatsApp>().EnviarPlantillaAsync(destino, ConfiguradorMeta.PlantillaAvisoSicoes, "es",
        ["Prueba de TI Bolivia", "Mensaje de prueba del sistema de prospectos", "Sin monto (prueba)", "Sin fecha (prueba)"], CancellationToken.None);
    Console.WriteLine(r.Exito ? $"OK enviado a ...{destino[^4..]} (id {r.ProveedorId})" : $"ERR {r.Error}");
    return;
}

// Envía a revisión de Meta la plantilla del aviso por WhatsApp al comercial cuando una empresa responde.
if (args.Contains("--crear-plantilla-aviso-interesado"))
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var nombre = AvisoInteresado.PlantillaAviso;
    try
    {
        var existe = (await sp.GetRequiredService<DiagnosticoWhatsApp>().ListarPlantillasAsync(CancellationToken.None))
            .FirstOrDefault(t => t.Nombre == nombre && t.Idioma == "es");
        if (existe is not null) Console.WriteLine($"OK {nombre}: ya existe en Meta ({existe.Estado})");
        else
        {
            await sp.GetRequiredService<ConfiguradorMeta>().CrearPlantillaUtilidadAsync(nombre, "es",
                AvisoInteresado.TextoPlantillaAviso, AvisoInteresado.EjemplosPlantillaAviso, CancellationToken.None);
            Console.WriteLine($"OK {nombre}: enviada a revisión de Meta");
        }
    }
    catch (Exception ex) { Console.WriteLine($"ERR {nombre}: {ex.Message}"); }
    return;
}

// Respuestas de empresas que nadie contestó todavía (60 días). Sin --aplicar solo cuenta; con --aplicar les responde
// por correo, avisa por WhatsApp al comercial de las que piden demo o preguntan, y le manda por correo el resumen
// con lo que escribió cada una. El registro del servidor es público: aquí no se imprime lo que escribieron.
if (args.Contains("--no-contactar"))
{
    // Aplica las bajas de PedidosNoContactar: estado «No contactar» y baja de correo y WhatsApp, para que ninguna campaña
    // les vuelva a escribir. Sin --aplicar solo muestra a quiénes encontraría.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var aplicar = args.Contains("--aplicar");
    var nombres = PedidosNoContactar.Lista.Select(x => x.Empresa.ToLower()).ToList();
    var candidatos = await db.Prospectos.Where(p => nombres.Contains(p.Empresa.ToLower())).ToListAsync();
    int marcados = 0, yaEstaban = 0;
    foreach (var p in candidatos)
    {
        var pedido = PedidosNoContactar.Buscar(p.Empresa);
        if (pedido is null) continue;
        if (p.Estado == EstadoProspecto.NoContactar && p.BajaEmail && p.BajaWhatsApp)
        { yaEstaban++; Console.WriteLine($"OK ya estaba | {p.Empresa} | {p.Id}"); continue; }
        marcados++; Console.WriteLine($"OK marcar    | {p.Empresa} | {p.Id} | estaba {p.Estado}");
        if (aplicar)
        {
            p.Estado = EstadoProspecto.NoContactar;
            p.BajaEmail = true;
            p.BajaWhatsApp = true;
            p.ActualizadoEn = DateTime.UtcNow;
            db.Interacciones.Add(new Interaccion { ProspectoId = p.Id, Tipo = TipoInteraccion.Sistema, Detalle = "No contactar: " + pedido.Motivo });
        }
    }
    foreach (var faltante in PedidosNoContactar.Lista.Where(x => candidatos.All(p => PedidosNoContactar.Buscar(p.Empresa) != x)))
        Console.WriteLine($"ERR no encontrada | {faltante.Empresa}");
    if (aplicar) await db.SaveChangesAsync();
    Console.WriteLine($"OK no contactar: {marcados} por marcar · {yaEstaban} ya estaban{(aplicar ? " · APLICADO" : " · ensayo, nada cambió")}");
    return;
}

if (args.Contains("--reclasificar-interesados"))
{
    // Los «interesados» que entraron antes de que el sistema reconociera los bots de WhatsApp (01/12/2026): saludos
    // automáticos y el botón «Ahora no» los dejaron como interesados y llenaron el informe diario de falsos negocios.
    // Se mira lo último que escribió cada uno: si es un contestador vuelve a «Contactado» (las campañas de recontacto lo
    // retoman), si dijo que no queda perdido y no se le escribe más. Sin --aplicar solo muestra lo que haría.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var aplicar = args.Contains("--aplicar");
    var interesados = await db.Prospectos.Include(p => p.Inscripciones).ThenInclude(i => i.Campana)
        .Where(p => p.Estado == EstadoProspecto.Interesado).ToListAsync();
    int bots = 0, noes = 0, quedan = 0;
    foreach (var p in interesados)
    {
        var m = await db.Mensajes.Where(x => x.ProspectoId == p.Id && x.Direccion == DireccionMensaje.Entrante)
            .OrderByDescending(x => x.CreadoEn).Select(x => new { x.Asunto, x.Cuerpo }).FirstOrDefaultAsync();
        if (m is null) { quedan++; Console.WriteLine($"OK queda  | {p.Empresa} | sin mensaje guardado"); continue; }
        var esBot = RespuestaAutomatica.EsContestador(m.Cuerpo);
        var intencion = RespuestaAutomatica.Clasificar(m.Cuerpo, m.Asunto);
        var texto = FichaInteresado.Extracto(m.Cuerpo, 70);
        if (intencion == IntencionRespuesta.NoInteresa)
        {
            noes++; Console.WriteLine($"OK no     | {p.Empresa} | {texto}");
            if (aplicar)
            {
                Respuestas.Registrar(p, p.UltimaRespuestaEn ?? DateTime.UtcNow, noInteresa: true);
                db.Interacciones.Add(new Interaccion { ProspectoId = p.Id, Tipo = TipoInteraccion.Sistema, Detalle = "Reclasificado: no le interesa (" + texto + ")" });
            }
        }
        else if (esBot)
        {
            bots++; Console.WriteLine($"OK bot    | {p.Empresa} | {texto}");
            if (aplicar)
            {
                p.Estado = EstadoProspecto.Contactado;
                p.ActualizadoEn = DateTime.UtcNow;
                db.Interacciones.Add(new Interaccion { ProspectoId = p.Id, Tipo = TipoInteraccion.Sistema, Detalle = "Reclasificado: era una respuesta automática (" + texto + ")" });
            }
        }
        else { quedan++; Console.WriteLine($"OK queda  | {p.Empresa} | {intencion} | {texto}"); }
    }
    if (aplicar) await db.SaveChangesAsync();
    Console.WriteLine($"OK interesados: {interesados.Count} · bots: {bots} · no les interesa: {noes} · quedan como interesados: {quedan}{(aplicar ? " · APLICADO" : " · ensayo, nada cambió")}");
    return;
}

if (args.Contains("--revisar-plantillas-sistema"))
{
    // Solo lectura: confirma en la base del servidor que los correos y WhatsApp del Sistema TIBolivia dicen GRATIS, llevan el
    // registro y no dicen nada de lo que ya no es cierto o todavía no se puede anunciar.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var lista = await db.Plantillas.Where(p => (p.Nombre.StartsWith("CRM ") && p.Canal == Canal.Email) || p.Nombre.StartsWith("WhatsApp Sistema ")).OrderBy(p => p.Nombre).ToListAsync();
    foreach (var p in lista)
    {
        var c = p.Cuerpo ?? "";
        var prohibido = PaqueteCampanas.ProhibidoEnCampanas.FirstOrDefault(x => c.Contains(x, StringComparison.OrdinalIgnoreCase));
        var bien = prohibido is null && !c.Contains("{Url") && !c.Contains("{s.")
            && (p.Canal != Canal.Email || (c.Contains("GRATIS") && c.Contains(PaqueteCampanas.UrlRegistroCrm)));
        Console.WriteLine($"{(bien ? "OK " : "ERR")} {p.Nombre}{(prohibido is null ? "" : $" | dice «{prohibido}»")}");
    }
    // Facturador y Novedades: el diagnóstico no muestra sus asuntos, así que esta es la única forma de confirmar que en la base
    // quedó el texto de la opción A (alta ante Impuestos incluida, instalación aparte). Solo lee.
    var facturador = await db.Plantillas.Where(p => p.Nombre.StartsWith("Facturación web ") || p.Nombre.StartsWith("Novedades "))
        .OrderBy(p => p.Nombre).ToListAsync();
    foreach (var p in facturador)
    {
        var problema = PaqueteCampanas.ProblemaEnFacturador(p.Nombre, p.Asunto, p.Cuerpo);
        Console.WriteLine($"{(problema is null ? "OK " : "ERR")} {p.Nombre}{(problema is null ? "" : $" | {problema}")}");
    }
    // Promoción del QR (aprobada el 18/12): cuántas plantillas del Sistema la llevan, para confirmar que llegó a la base.
    var conPromo = lista.Count(p => (p.Cuerpo ?? "").Contains(PaqueteCampanas.PromoQrMensual));
    Console.WriteLine($"OK plantillas del Sistema con la promoción del QR: {conPromo}");
    var inscritos = await db.Inscripciones.CountAsync(i => i.Campana.Nombre.StartsWith("Sistema TIBolivia"));
    Console.WriteLine($"OK plantillas: {lista.Count} · inscritos en las campañas del Sistema TIBolivia: {inscritos}");
    return;
}

if (args.Contains("--responder-pendientes"))
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var aplicar = args.Contains("--aplicar");
    var db = sp.GetRequiredService<AppDbContext>();
    var desde = DateTime.UtcNow.AddDays(-60);
    var entrantes = await db.Mensajes
        .Where(m => m.Direccion == DireccionMensaje.Entrante && m.Estado == EstadoMensaje.Recibido && m.CreadoEn >= desde
            && m.Prospecto!.Empresa != "(sin empresa)")
        .OrderBy(m => m.CreadoEn).Select(m => new { m.ProspectoId, m.Canal, m.Asunto, m.Cuerpo, m.CreadoEn }).ToListAsync();
    var porEmpresa = entrantes.GroupBy(m => m.ProspectoId).Select(g => g.Last()).ToList();
    var marcas = await db.Interacciones.Where(i => i.Detalle.StartsWith(RespuestaAutomatica.MarcaInteraccion))
        .Select(i => new { i.ProspectoId, i.Fecha }).ToListAsync();
    // Si ya le respondimos en los últimos 3 días, lo que llegó después es su contestador: no se cuenta de nuevo.
    var hace3Dias = DateTime.UtcNow.AddDays(-3);
    var pendientes = porEmpresa.Where(m => !marcas.Any(x => x.ProspectoId == m.ProspectoId && (x.Fecha >= m.CreadoEn || x.Fecha >= hace3Dias))).ToList();
    Console.WriteLine($"OK empresas que respondieron en 60 días: {porEmpresa.Count}; sin respuesta nuestra: {pendientes.Count}");

    var respuesta = sp.GetRequiredService<RespuestaAutomatica>();
    var aviso = sp.GetRequiredService<AvisoInteresado>();
    var campanas = sp.GetRequiredService<IOptions<CampanasOptions>>().Value;
    var resumen = new System.Text.StringBuilder();
    int enviadas = 0, sinCorreo = 0, noInteresa = 0;
    foreach (var m in pendientes)
    {
        var p = await db.Prospectos.FirstAsync(x => x.Id == m.ProspectoId);
        var intencion = RespuestaAutomatica.Clasificar(m.Cuerpo, m.Asunto);
        var paso = RespuestaAutomatica.PasoSiguiente(intencion);
        Console.WriteLine($"OK   {intencion}{(string.IsNullOrWhiteSpace(p.Email) || p.BajaEmail ? " (sin correo válido)" : "")}");
        if (intencion == IntencionRespuesta.NoInteresa) noInteresa++;
        if (!aplicar) continue;
        var enviada = await respuesta.ResponderAsync(p, m.Asunto, m.Cuerpo, CancellationToken.None);
        if (enviada) enviadas++; else if (intencion != IntencionRespuesta.NoInteresa) sinCorreo++;
        if (intencion is IntencionRespuesta.PideDemo or IntencionRespuesta.Pregunta)
            await aviso.AvisarPorWhatsAppAsync(p, m.Canal == Canal.Email ? "correo" : "WhatsApp", m.Cuerpo, paso, CancellationToken.None);
        resumen.Append($"<p style=\"font-size:14px;margin:14px 0 0;\"><b>{System.Net.WebUtility.HtmlEncode(paso)}</b> · " +
            $"{(enviada ? "le respondimos por correo hoy" : "no se le pudo responder por correo: llámelo")}</p>");
        resumen.Append(FichaInteresado.Html(p, null, m.Asunto, m.Cuerpo, m.CreadoEn, campanas.UrlPublica));
    }
    if (aplicar)
    {
        var o = sp.GetRequiredService<IOptions<ReportesOptions>>().Value;
        if (!string.IsNullOrWhiteSpace(o.Para) && pendientes.Count > 0)
        {
            var html = "<div style=\"font-family:Arial,Helvetica,sans-serif;max-width:620px;color:#1f2937;\">" +
                $"<p style=\"font-size:15px;\">Se respondió por correo a {enviadas} empresas que habían contestado las campañas. " +
                "Abajo está lo que escribió cada una, con su teléfono para llamar. Las que piden demo o hicieron una pregunta, primero.</p>" +
                resumen + "</div>";
            var r = await sp.GetRequiredService<IEnviadorEmail>().EnviarAsync(new CorreoSaliente(o.Para, null,
                $"Respuestas de empresas: {pendientes.Count} contestadas hoy", html, campanas.UrlPublica, null, Copia: o.Copia, Interno: true), CancellationToken.None);
            Console.WriteLine(r.Exito ? "OK resumen enviado al correo del dueño" : $"ERR resumen: {r.Error}");
        }
        Console.WriteLine($"OK respondidas por correo: {enviadas}; sin correo válido: {sinCorreo}; no les interesa: {noInteresa}");
    }
    else Console.WriteLine("OK ensayo: no se envió nada (agregue --aplicar)");
    return;
}

// WhatsApp de seguimiento (plantilla aprobada "seguimiento_propuesta") a una empresa que YA respondió y pidió que le
// escriban por WhatsApp, al número que ella indicó. Solo a empresas con una respuesta registrada: no es un envío masivo.
// dotnet TiBolivia.Prospeccion.dll --whatsapp-seguimiento <idProspecto> <telefono> "<tema>"
if (args.Contains("--whatsapp-seguimiento"))
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var resto = args.SkipWhile(a => a != "--whatsapp-seguimiento").Skip(1).ToArray();
    var db = sp.GetRequiredService<AppDbContext>();
    var tel = resto.Length > 1 ? Telefonos.Normalizar(resto[1]) : null;
    if (resto.Length < 3 || !int.TryParse(resto[0], out var id) || tel is null) { Console.WriteLine("ERR uso: --whatsapp-seguimiento <id> <telefono> \"<tema>\""); return; }
    var p = await db.Prospectos.FirstOrDefaultAsync(x => x.Id == id);
    if (p is null || !await db.Mensajes.AnyAsync(m => m.ProspectoId == id && m.Direccion == DireccionMensaje.Entrante))
    { Console.WriteLine("ERR esa empresa no tiene una respuesta registrada"); return; }
    if (p.BajaWhatsApp) { Console.WriteLine("ERR la empresa pidió no recibir WhatsApp"); return; }
    string[] parametros = [AvisoInteresado.Limpio("equipo de " + p.Empresa), AvisoInteresado.Limpio(resto[2]), AvisoInteresado.Limpio(p.Empresa)];
    var r = await sp.GetRequiredService<IEnviadorWhatsApp>().EnviarPlantillaAsync(tel, "seguimiento_propuesta", "es", parametros, CancellationToken.None);
    // Las respuestas por WhatsApp se reconocen por el teléfono: se guarda el que la empresa pidió usar.
    if (r.Exito && p.Telefono != tel)
    {
        p.Notas = ((p.Notas ?? "") + $" | Teléfono anterior {p.Telefono}: la empresa pidió que le escriban al WhatsApp {tel}.").Trim(' ', '|');
        p.Telefono = tel;
    }
    db.Mensajes.Add(new Mensaje { ProspectoId = p.Id, Canal = Canal.WhatsApp, Direccion = DireccionMensaje.Saliente,
        Cuerpo = $"Plantilla seguimiento_propuesta: {string.Join(" | ", parametros)}", Estado = r.Exito ? EstadoMensaje.Enviado : EstadoMensaje.Fallido,
        ProveedorId = r.ProveedorId, Error = r.Error });
    db.Interacciones.Add(new Interaccion { ProspectoId = p.Id, Tipo = TipoInteraccion.Sistema,
        Detalle = r.Exito ? $"WhatsApp de seguimiento enviado al {tel}, que la empresa pidió usar." : $"No salió el WhatsApp de seguimiento: {r.Error}" });
    await db.SaveChangesAsync();
    Console.WriteLine(r.Exito ? $"OK WhatsApp enviado a ...{tel[^4..]}" : $"ERR {r.Error}");
    return;
}

// Saca el número de la API de WhatsApp para usarlo en la app WhatsApp Business. Pedido explícito de gerencia (04/12/2026).
// dotnet TiBolivia.Prospeccion.dll --liberar-numero 64609998
if (args.Contains("--liberar-numero"))
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var confirmacion = args.SkipWhile(a => a != "--liberar-numero").Skip(1).FirstOrDefault() ?? "";
    try
    {
        var info = await sp.GetRequiredService<DiagnosticoWhatsApp>().ObtenerNumeroAsync(CancellationToken.None);
        Console.WriteLine($"OK número configurado: {info.Numero} ({info.NombreVerificado})");
        var r = await sp.GetRequiredService<ConfiguradorMeta>().LiberarNumeroAsync(confirmacion, info.Numero ?? "", CancellationToken.None);
        Console.WriteLine($"OK Meta respondió: {r}");
    }
    catch (Exception ex) { Console.WriteLine($"ERR {ex.Message}"); }
    try
    {
        var estado = await sp.GetRequiredService<DiagnosticoWhatsApp>().ListarNumerosAsync(CancellationToken.None);
        foreach (var n in estado) Console.WriteLine($"OK en la cuenta: {n.Numero} · estado {n.Estado} · verificación {n.Verificacion}");
    }
    catch (Exception ex) { Console.WriteLine($"ERR no se pudo leer el estado: {ex.Message}"); }
    return;
}

// Prueba de solo lectura de la comprobación de correos: verifica una muestra de la base y no marca nada.
// dotnet TiBolivia.Prospeccion.dll --verificar-correos 200
if (args.Contains("--verificar-correos"))
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var cantidad = int.TryParse(args.SkipWhile(a => a != "--verificar-correos").Skip(1).FirstOrDefault(), out var n) ? Math.Clamp(n, 1, 500) : 100;
    var db = sp.GetRequiredService<AppDbContext>();
    var correos = await db.Prospectos
        .Where(p => p.Email != null && p.Email != "" && !p.BajaEmail && (p.Estado == EstadoProspecto.Nuevo || p.Estado == EstadoProspecto.Contactado))
        .OrderBy(p => EF.Functions.Random()).Select(p => p.Email!).Take(cantidad).ToListAsync();
    // La prueba se hace aunque la comprobación esté apagada para las campañas: así se puede mirar antes de activarla.
    var o = sp.GetRequiredService<IOptions<VerificacionCorreoOptions>>().Value;
    var verificador = new VerificadorCorreo(sp.GetRequiredService<IConsultaDns>(), sp.GetRequiredService<ISondaSmtp>(),
        Options.Create(new VerificacionCorreoOptions { Habilitada = true, ProbarBuzon = o.ProbarBuzon, NombreHelo = o.NombreHelo, TimeoutSegundos = o.TimeoutSegundos }),
        TimeProvider.System, sp.GetRequiredService<ILogger<VerificadorCorreo>>());
    var resultados = new List<(string Email, ResultadoVerificacion R)>();
    foreach (var e in correos) resultados.Add((e, await verificador.VerificarAsync(e, CancellationToken.None)));
    Console.WriteLine($"OK muestra de {resultados.Count} correos (solo lectura, no se marcó nada)");
    foreach (var g in resultados.GroupBy(r => r.R.Estado)) Console.WriteLine($"OK {g.Key}: {g.Count()}");
    foreach (var g in resultados.Where(r => r.R.Estado != EstadoVerificacion.Valido).GroupBy(r => r.R.Motivo.Split(" dice ")[0].Split(" no existe")[0]).OrderByDescending(g => g.Count()).Take(12))
        Console.WriteLine($"OK   {g.Count()} × {g.Key}");
    foreach (var g in resultados.Where(r => r.R.Estado == EstadoVerificacion.Invalido).GroupBy(r => r.Email.Split('@')[1].ToLowerInvariant()).OrderByDescending(g => g.Count()).Take(10))
        Console.WriteLine($"OK   inválidos en {g.Key}: {g.Count()}");
    foreach (var g in resultados.Where(r => r.R.Estado == EstadoVerificacion.Desconocido).GroupBy(r => r.Email.Split('@')[1].ToLowerInvariant()).OrderByDescending(g => g.Count()).Take(15))
        Console.WriteLine($"OK   sin respuesta en {g.Key}: {g.Count()}");
    return;
}

if (args.Contains("--plantillas-meta"))
{
    using var scope = app.Services.CreateScope();
    var diag = scope.ServiceProvider.GetRequiredService<DiagnosticoWhatsApp>();
    try
    {
        var n = await diag.ObtenerNumeroAsync(CancellationToken.None);
        Console.WriteLine($"Número: {n.Numero} · Nombre: {n.NombreVerificado} ({n.EstadoNombre}) · Calidad: {n.Calidad} · Límite: {n.LimiteMensajes}");
        try { foreach (var l in await diag.InventarioPortafolioAsync(CancellationToken.None)) Console.WriteLine(l); }
        catch (Exception ex) { Console.WriteLine("No se pudo leer el portafolio: " + ex.Message); }
        var meta = await diag.ListarPlantillasAsync(CancellationToken.None);
        Console.WriteLine($"Plantillas en Meta: {meta.Count}");
        foreach (var t in meta)
            Console.WriteLine($"  {t.Nombre} [{t.Idioma}] {t.Categoria}: {t.Estado}{(string.IsNullOrEmpty(t.Motivo) || t.Motivo == "NONE" ? "" : " · motivo: " + t.Motivo)}");
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var usadas = await db.Plantillas.Where(p => p.Canal == Canal.WhatsApp && p.WhatsAppPlantillaMeta != null).ToListAsync();
        Console.WriteLine("Plantillas del sistema que usan una plantilla de Meta:");
        foreach (var p in usadas)
        {
            var m = meta.FirstOrDefault(x => x.Nombre == p.WhatsAppPlantillaMeta && x.Idioma == p.WhatsAppIdioma);
            Console.WriteLine($"  {p.Nombre} -> {p.WhatsAppPlantillaMeta} [{p.WhatsAppIdioma}]: {m?.Estado ?? "NO EXISTE EN META"}");
        }
    }
    catch (Exception ex) { Console.WriteLine("Error consultando Meta: " + ex.Message); }
    return;
}

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapGet("/health", () => Results.Text("ok")).AllowAnonymous();
app.MapWhatsAppWebhook();
app.MapTextMeBotWebhook();
app.MapRazorPages().WithStaticAssets();

app.Run();
