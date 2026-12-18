using TiBolivia.Prospeccion.Domain;

namespace TiBolivia.Prospeccion.Data;

/// <summary>
/// Campañas del Sistema TIBolivia (el CRM, crm.tibolivia.com), lanzado el 05/12/2026: la empresa se registra sola en
/// sistema.tibolivia.com/registro. Por eso el correo no pide una demo: lleva directo al registro, que es donde se cierra sin depender
/// de que alguien llame. Una campaña por rubro del CRM, con lo que ese rubro trae de propio; la llamada queda como tarea manual.
/// Oferta desde el 09/12/2026 (docs/campana/PARA_LA_CAMPANA_09-12-2026.md del CRM), con los planes del 14/12/2026: el sistema empieza
/// GRATIS* (TIBolivia define el tiempo del período gratis) y el cobro con QR no tiene costo solo en el plan gratis, como dice tibolivia.com.
/// En lo público solo se dice «GRATIS»: ni el tope, ni los escalones, ni precios en dólares, ni la promoción ni la prueba de 15 días,
/// que ya no existen. Solo virtudes, sin nombrar a otros sistemas. Todavía NO se dice que la IA carga productos ni «empresa
/// certificada». La venta sin internet se anuncia desde el 09/12 (la publicó el CRM), pero sin prometer facturas sin internet.
/// Las reglas de inscripción están en appsettings.json (Campanas:OtrasAutoInscripciones).
/// </summary>
public static partial class PaqueteCampanas
{
    public const string UrlRegistroCrm = "https://sistema.tibolivia.com/registro";
    public const string UrlPaginaSistema = "https://tibolivia.com/sistema/";
    public const string UrlGuiaSistema = "https://tibolivia.com/sistema/ayuda/";

    /// <summary>Lo que se dice de la oferta, igual en todos los correos. Frases que ya no se pueden decir: ver ProhibidoEnCampanas.</summary>
    public const string ParrafoGratisSistema =
        "<b>El Sistema TIB empieza GRATIS*</b> y, en el plan gratis, el <b>cobro con QR no tiene costo</b>: no le pedimos tarjeta ni tiene que instalar nada. " +
        "Trae miles de productos ya cargados con precio de referencia, listos para vender con un clic, y le damos <b>soporte en línea por WhatsApp</b>.</p>\n" + NotaGratisSistema;

    private const string NotaGratisSistema = "<p style=\"font-size:12px;color:#666;\">*TIBolivia se reserva el derecho de definir el tiempo del período gratis.</p>";

    /// <summary>
    /// La promoción del QR, con la frase oficial de PLANES.md (wmagne/tibolivia-skills), versión 17/12/2026 (5), tal cual: tutea
    /// aunque el correo trate de usted, porque así la aprobó Waldo el 18/12. Es solo para planes mensuales: el plan gratis no
    /// cambia y sigue sin plazo.
    /// </summary>
    public const string PromoQrMensual = "3 primeros meses de QR sin costo al suscribirte a un plan mensual";

    /// <summary>Lo que va en el primer correo de cada rubro: el párrafo de GRATIS con el renglón de la promoción y su nota.</summary>
    public const string ParrafoGratisConPromoQr =
        "<b>El Sistema TIB empieza GRATIS*</b> y, en el plan gratis, el <b>cobro con QR no tiene costo</b>: no le pedimos tarjeta ni tiene que instalar nada. " +
        "Trae miles de productos ya cargados con precio de referencia, listos para vender con un clic, y le damos <b>soporte en línea por WhatsApp</b>.</p>\n" +
        "<p>Y cuando quiera pasar a un plan mensual: <b>" + PromoQrMensual + "</b>.**</p>\n" + NotaGratisSistema +
        "\n<p style=\"font-size:12px;color:#666;\">**Para empresas nuevas, una vez por empresa. No aplica al QR externo.</p>";

    /// <summary>La misma promoción en las tareas de WhatsApp y el guion de llamada, que no llevan notas al pie.</summary>
    public const string FrasePromoQrHablada = "Y si más adelante elige un plan mensual: " + PromoQrMensual + " (para empresas nuevas, una vez por empresa).";

    /// <summary>
    /// Lo que ya no es cierto (precios, promoción y prueba de 15 días) o todavía no se puede anunciar. Las pruebas revisan que ninguna
    /// campaña del Sistema lo diga. Desde el 13/12/2026 tampoco se nombra el alcohol en nada público (regla de Waldo, después de que
    /// TikTok bloqueara la cuenta): el sitio ya sacó las licorerías y las campañas no pueden volver a traerlas.
    /// </summary>
    /// <summary>Módulos que no vienen con el plan aunque sean el rubro de la empresa (planes del 14/12/2026).</summary>
    public static readonly string[] ModulosQueSeSuman = ["inmobiliaria", "condominios", "transporte", "surtidores"];

    public static readonly string[] ProhibidoEnCampanas =
        ["US$", "USD", "15 días", "15/12", "factura sin internet", "facturas sin internet", "facturar sin internet", "certificad", "la IA carga", "inteligencia artificial carga",
         "licor", "six pack", "cerveza", "alcohol", "QR también", "Sistema TIBolivia"];

    /// <summary>
    /// El enlace al registro con utm_source, utm_medium y utm_campaign: el CRM los guarda con cada empresa que se registra, y así
    /// se sabe qué campaña y qué medio la trajo. El nombre de la campaña va sin tildes ni espacios para que se lea igual en el reporte.
    /// </summary>
    public static string UrlRegistro(string medio, string clave) =>
        $"{UrlRegistroCrm}?utm_source={medio}&utm_medium=prospeccion&utm_campaign=sistema-{Slug(clave)}";

    internal static string Slug(string texto)
    {
        var sinTildes = new string(texto.Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray());
        return System.Text.RegularExpressions.Regex.Replace(sinTildes.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
    }

    private static string BotonRegistro(string texto, string url) =>
        $"<p style=\"margin:18px 0;\"><a href=\"{url}\" style=\"display:inline-block;background:#00a8a8;color:#ffffff;text-decoration:none;" +
        $"font-weight:bold;padding:12px 20px;border-radius:8px;\">{texto}</a></p>";

    private static async Task SistemaTiboliviaAsync(AppDbContext db)
    {
        const string firma = "<p style=\"margin-top:20px;\">Saludos cordiales,<br><b>{{Comercial}}</b> · TIBolivia<br>{{EmailComercial}} · {{TelefonoComercial}}</p>";
        const string titulo = "<h2 style=\"color:#0d47a1;font-size:22px;margin:0 0 16px;\">";
        const string destacado = "<p style=\"background:#e8f1fb;border-left:4px solid #1565c0;padding:12px 16px;border-radius:4px;\">";
        var precios = ParrafoGratisSistema;

        var sistema = await ServicioAsync(db, "Sistema TIBolivia (CRM): prueba gratis",
            "Sistema de ventas, inventario, caja, compras y contabilidad en la nube, por rubro, con cobros QR y facturación SIAT. " +
            "La empresa se registra sola en sistema.tibolivia.com/registro. El sistema empieza gratis; en el plan gratis el cobro con QR no tiene costo.");

        (string Clave, string Para, string Asunto, string Titulo, string[] Puntos, string? Modulo)[] rubros =
        [
            ("Farmacias", "farmacias",
                "{{Empresa}}: use GRATIS el sistema para farmacias",
                "Lotes, vencimientos y recetas, sin papel",
                ["Venta por <b>lote con vencimiento</b>: sale primero lo que vence primero y le avisa lo que está por vencer.",
                 "Venta por <b>blíster o caja</b>, búsqueda por principio activo y equivalentes.",
                 "Recetas y <b>libro de controlados</b>, médicos y regente."], null),
            ("Tiendas", "tiendas, minimarkets y almacenes",
                "{{Empresa}}: use GRATIS el sistema para su tienda",
                "Cobre rápido con código de barras y sepa qué tiene",
                ["Punto de venta rápido con <b>código de barras</b>.",
                 "Presentaciones (<b>unidad, paquete, docena, caja</b>) y promociones.",
                 "Inventario por sucursal, caja por turno y <b>delivery</b>."], null),
            ("Ferreterías", "ferreterías",
                "{{Empresa}}: use GRATIS el sistema para ferreterías",
                "Miles de productos, cualquier unidad, todo controlado",
                ["Venta por <b>metro, kilo, unidad, paquete o caja</b>, con fraccionamiento.",
                 "<b>Proformas</b> que se convierten en venta con un clic.",
                 "Ventas al <b>crédito</b> y cuentas por cobrar al día."], null),
            ("Restaurantes", "restaurantes y venta de comida",
                "{{Empresa}}: use GRATIS el sistema para su restaurante",
                "Pedidos, caja e insumos en un solo lugar",
                ["Productos con <b>sabores, tamaños y extras</b>.",
                 "<b>Recetas e insumos</b>: cada venta descuenta lo que usó.",
                 "<b>Delivery</b> y cobro con QR confirmado por el banco."], null),
            ("Gimnasios", "gimnasios y academias",
                "{{Empresa}}: use GRATIS el sistema para su gimnasio",
                "Membresías y control de ingreso sin cuadernos",
                ["<b>Planes de membresía</b> libres o por sesiones.",
                 "Recepción con <b>control de ingreso por carnet</b>.",
                 "Renovaciones sin perder días y opción de <b>congelar</b> la membresía."], "gimnasio"),
            ("Inmobiliarias", "inmobiliarias y urbanizadoras",
                "{{Empresa}}: use GRATIS el sistema para sus lotes",
                "Lotes, cuotas y mora bajo control",
                ["<b>Urbanizaciones con plano</b> y estado de cada lote.",
                 "Contratos en <b>cuotas en bolivianos o dólares</b>, con tipo de cambio.",
                 "Mora y cobranza, y una <b>cuenta del cliente con QR</b> para pagar sus cuotas."], "inmobiliaria"),
            // Rubros nuevos del sitio desde el 08/12 (sección «Ahora también para condominios y estaciones de servicio»).
            ("Condominios", "administradoras de condominios y edificios",
                "{{Empresa}}: expensas, mora y portería de sus condominios en un solo sistema",
                "Expensas al día y portería con QR",
                ["Unidades con coeficiente y <b>expensas</b> por coeficiente, m² o fijas, con cuotas extraordinarias.",
                 "Cobro con recibo, <b>morosidad con aviso por WhatsApp</b>, gastos e informe para la asamblea.",
                 "<b>Portería y seguridad</b>: autorizados con permiso QR, turnos de guardia y rondas con QR en el mapa."], "condominios"),
            ("Estaciones de servicio", "estaciones de servicio",
                "{{Empresa}}: turnos, tanques y flotas de su estación en un solo sistema",
                "Turnos de playeros cuadrados y tanques bajo control",
                ["<b>Venta en playa</b> con placa y turnos del playero con lectura de totalizadores y arqueo.",
                 "<b>Tanques</b>, cisternas y varillaje, y precios con historial.",
                 "<b>Flotas con crédito</b>, cupos y vales. No emite todavía la factura de combustible."], "surtidores"),
        ];

        foreach (var r in rubros)
        {
            var lista = string.Join("\n", r.Puntos.Select(p => $"  <li>{p}</li>"));
            // Desde el 14/12/2026 el plan trae el módulo del rubro, salvo condominios, inmobiliaria, transporte y surtidores, que se suman
            // aparte aunque sean el rubro de la empresa. El precio no va: este repositorio es público y los planes se ven en el sistema.
            var modulo = r.Modulo is null ? ""
                : ModulosQueSeSuman.Contains(r.Modulo) ? $"<p>El <b>módulo de {r.Modulo}</b> se suma a su plan.</p>"
                : $"<p>El sistema ya trae incluido el <b>módulo de {r.Modulo}</b>: no se contrata aparte.</p>";
            await CampanaAsync(db, $"Sistema TIBolivia: prueba gratis ({r.Clave})",
                $"Para {r.Para}. Correo con el enlace al registro gratis del CRM, seguimiento a los 4 días y llamada (tarea) a los 3 siguientes.",
                sistema,
                [
                    new(0, await CorreoVigenteAsync(db, $"CRM {r.Clave} 1 · Prueba gratis", r.Asunto,
                        titulo + r.Titulo + "</h2>" + $"""
                        <p>Estimados de {"{{Empresa}}"}:</p>
                        <p>Soy {"{{Comercial}}"}, de <b>TIBolivia</b>. Acabamos de abrir el <b>Sistema TIB</b>, pensado para {r.Para}:</p>
                        <ul>
                        {lista}
                          <li>Caja, compras, inventario con aviso de stock bajo, varias sucursales con usuarios y permisos, y la ganancia del día, desde la computadora o el celular.</li>
                          <li><b>Cobro con QR</b> del banco que se confirma solo. La <b>facturación electrónica</b> es un módulo aparte.</li>
                          <li><b>Si se corta el internet, sigue vendiendo</b>: todo se guarda y se sube solo cuando vuelve.</li>
                        </ul>
                        """ + destacado + ParrafoGratisConPromoQr + modulo
                        + BotonRegistro("Empezar gratis", UrlRegistro("correo", r.Clave)) + $"""
                        <p style="font-size:14px;color:#6b7280;">El registro toma unos minutos: le enviamos un código a su correo y el sistema crea su empresa.
                        Antes, si quiere, mire <a href="{UrlPaginaSistema}">cómo funciona</a> y la <a href="{UrlGuiaSistema}">guía con videos</a>.</p>
                        """ + """
                        {{BotonesContacto}}
                        """ + firma)),
                    new(4, await CorreoVigenteAsync(db, $"CRM {r.Clave} 2 · Seguimiento", "Re: " + r.Asunto,
                        """
                        <p>Estimados de {{Empresa}}:</p>
                        <p>Retomo mi correo sobre el Sistema TIB. Lo pueden usar con sus propios productos desde hoy.
                        Si prefieren que lo configuremos juntos, respondan este correo o escríbannos por WhatsApp y les ayudamos.</p>
                        """ + destacado + precios + modulo + BotonRegistro("Crear mi empresa gratis", UrlRegistro("correo", r.Clave)) + """
                        <p>Si no es el momento, me lo indican y no les vuelvo a escribir.</p>
                        {{BotonesContacto}}
                        """ + firma)),
                    new(3, await TareaVigenteAsync(db, $"CRM {r.Clave} 3 · Llamada (tarea)", $"Llamar a {{{{Empresa}}}} por el Sistema TIB gratis",
                        $"Guion: \"Buenos días, soy {{{{Comercial}}}} de TIBolivia. Les escribimos sobre el Sistema TIB para {r.Para}, que empieza gratis, y en el plan gratis el cobro con QR no tiene costo. " + FrasePromoQrHablada + $" ¿Qué usan hoy para vender y controlar el inventario?\" " +
                        $"Si le interesa, ayúdele a registrarse en {UrlRegistro("llamada", r.Clave)} durante la llamada.")),
                ], activa: true);
        }
    }

    /// <summary>
    /// Como CorreoAsync, pero si la plantilla ya existe le pone el texto de ahora. Solo para estas campañas: el precio y la
    /// promoción cambian con el sitio, y el correo tiene que decir lo mismo que la página a la que lleva.
    /// </summary>
    private static async Task<Plantilla> CorreoVigenteAsync(AppDbContext db, string nombre, string asunto, string cuerpo)
    {
        var p = await CorreoAsync(db, nombre, asunto, cuerpo);
        p.Asunto = asunto;
        p.Cuerpo = cuerpo;
        return p;
    }

    private static async Task<Plantilla> TareaVigenteAsync(AppDbContext db, string nombre, string titulo, string texto)
    {
        var p = await TareaAsync(db, nombre, titulo, texto);
        p.Asunto = titulo;
        p.Cuerpo = texto;
        return p;
    }
}
