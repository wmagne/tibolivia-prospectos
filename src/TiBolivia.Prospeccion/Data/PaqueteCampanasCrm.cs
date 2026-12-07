using TiBolivia.Prospeccion.Domain;

namespace TiBolivia.Prospeccion.Data;

/// <summary>
/// Campañas del Sistema TIBolivia (el CRM, crm.tibolivia.com), lanzado el 05/12/2026: la empresa se registra sola y prueba
/// gratis 15 días con su propia empresa, sin NIT ni tarjeta, y paga el plan con QR desde el mismo sistema. Por eso el
/// correo no pide una demo: lleva directo al registro, que es donde se cierra la venta sin depender de que alguien llame.
/// Una campaña por rubro del CRM, con lo que ese rubro trae de propio. Todo por correo (desde el 04/12 no se usa WhatsApp
/// por Meta); la llamada queda como tarea manual. Precio y enlaces: los de la página tibolivia.com/sistema/ (07/12/2026):
/// US$ 20 al mes, con la promoción de US$ 10 los 3 primeros meses para quien se registre hasta el 15/12/2026.
/// Las reglas de inscripción están en appsettings.json (Campanas:OtrasAutoInscripciones).
/// </summary>
public static partial class PaqueteCampanas
{
    public const string UrlRegistroCrm = "https://sistema.tibolivia.com/registro";
    public const string UrlPaginaSistema = "https://tibolivia.com/sistema/";
    public const string UrlGuiaSistema = "https://tibolivia.com/sistema/ayuda/";

    /// <summary>Último día de la promoción del sitio. Después el correo dice solo el precio normal.</summary>
    public static readonly DateTime FinPromocionSistema = new(2026, 12, 16, 4, 0, 0, DateTimeKind.Utc); // 15/12 a medianoche de Bolivia

    /// <summary>
    /// El párrafo del precio, el mismo que publica el sitio. Se arma al iniciar el sistema: como cada día se reinicia con la
    /// lista nueva, el 16/12 los correos dejan de ofrecer una promoción vencida sin que nadie tenga que acordarse.
    /// </summary>
    public static string ParrafoPrecioSistema(DateTime ahoraUtc) =>
        "<b>Pruébelo gratis 15 días</b> con su propia empresa: no le pedimos NIT ni tarjeta, y lo que cargue no se pierde si después contrata. " +
        (ahoraUtc < FinPromocionSistema
            ? "Si se registra <b>hasta el 15/12/2026, sus 3 primeros meses cuestan US$ 10 al mes</b> (mitad de precio); después, US$ 20 al mes. "
            : "Después, <b>US$ 20 al mes</b>. ") +
        "Se paga en bolivianos, al tipo de cambio oficial del día, con QR o transferencia desde el mismo sistema.</p>";

    private static string BotonRegistro(string texto) =>
        $"<p style=\"margin:18px 0;\"><a href=\"{UrlRegistroCrm}\" style=\"display:inline-block;background:#00a8a8;color:#ffffff;text-decoration:none;" +
        $"font-weight:bold;padding:12px 20px;border-radius:8px;\">{texto}</a></p>";

    private static async Task SistemaTiboliviaAsync(AppDbContext db)
    {
        const string firma = "<p style=\"margin-top:20px;\">Saludos cordiales,<br><b>{{Comercial}}</b> · TIBolivia<br>{{EmailComercial}} · {{TelefonoComercial}}</p>";
        const string titulo = "<h2 style=\"color:#0d47a1;font-size:22px;margin:0 0 16px;\">";
        const string destacado = "<p style=\"background:#e8f1fb;border-left:4px solid #1565c0;padding:12px 16px;border-radius:4px;\">";
        var precios = ParrafoPrecioSistema(DateTime.UtcNow);

        var sistema = await ServicioAsync(db, "Sistema TIBolivia (CRM): prueba gratis",
            "Sistema de ventas, inventario, caja, compras y contabilidad en la nube, por rubro, con cobros QR y facturación SIAT. " +
            "La empresa se registra sola en sistema.tibolivia.com/registro, prueba 15 días gratis y paga el plan con QR. US$ 20 al mes.");

        (string Clave, string Para, string Asunto, string Titulo, string[] Puntos)[] rubros =
        [
            ("Farmacias", "farmacias",
                "{{Empresa}}: pruebe gratis 15 días el sistema para farmacias",
                "Lotes, vencimientos y recetas, sin papel",
                ["Venta por <b>lote con vencimiento</b>: sale primero lo que vence primero y le avisa lo que está por vencer.",
                 "Venta por <b>blíster o caja</b>, búsqueda por principio activo y equivalentes.",
                 "Recetas y <b>libro de controlados</b>, médicos y regente."]),
            ("Tiendas", "tiendas, minimarkets y licorerías",
                "{{Empresa}}: pruebe gratis 15 días el sistema para su tienda",
                "Cobre rápido con código de barras y sepa qué tiene",
                ["Punto de venta rápido con <b>código de barras</b>.",
                 "Presentaciones (<b>unidad, six pack, docena, caja</b>) y promociones.",
                 "Inventario por sucursal, caja por turno y <b>delivery</b>."]),
            ("Ferreterías", "ferreterías",
                "{{Empresa}}: pruebe gratis 15 días el sistema para ferreterías",
                "Miles de productos, cualquier unidad, todo controlado",
                ["Venta por <b>metro, kilo, unidad, paquete o caja</b>, con fraccionamiento.",
                 "<b>Proformas</b> que se convierten en venta con un clic.",
                 "Ventas al <b>crédito</b> y cuentas por cobrar al día."]),
            ("Restaurantes", "restaurantes y venta de comida",
                "{{Empresa}}: pruebe gratis 15 días el sistema para su restaurante",
                "Pedidos, caja e insumos en un solo lugar",
                ["Productos con <b>sabores, tamaños y extras</b>.",
                 "<b>Recetas e insumos</b>: cada venta descuenta lo que usó.",
                 "<b>Delivery</b> y cobro con QR confirmado por el banco."]),
            ("Gimnasios", "gimnasios y academias",
                "{{Empresa}}: pruebe gratis 15 días el sistema para su gimnasio",
                "Membresías y control de ingreso sin cuadernos",
                ["<b>Planes de membresía</b> libres o por sesiones.",
                 "Recepción con <b>control de ingreso por carnet</b>.",
                 "Renovaciones sin perder días y opción de <b>congelar</b> la membresía."]),
            ("Inmobiliarias", "inmobiliarias y urbanizadoras",
                "{{Empresa}}: pruebe gratis 15 días el sistema para sus lotes",
                "Lotes, cuotas y mora bajo control",
                ["<b>Urbanizaciones con plano</b> y estado de cada lote.",
                 "Contratos en <b>cuotas en Bs o USD</b>, con tipo de cambio.",
                 "Mora y cobranza, y una <b>cuenta del cliente con QR</b> para pagar sus cuotas."]),
        ];

        foreach (var r in rubros)
        {
            var lista = string.Join("\n", r.Puntos.Select(p => $"  <li>{p}</li>"));
            await CampanaAsync(db, $"Sistema TIBolivia: prueba gratis ({r.Clave})",
                $"Para {r.Para}. Correo con el enlace al registro de prueba gratis del CRM, seguimiento a los 4 días y llamada (tarea) a los 3 siguientes.",
                sistema,
                [
                    new(0, await CorreoVigenteAsync(db, $"CRM {r.Clave} 1 · Prueba gratis", r.Asunto,
                        titulo + r.Titulo + "</h2>" + $"""
                        <p>Estimados de {"{{Empresa}}"}:</p>
                        <p>Soy {"{{Comercial}}"}, de <b>TIBolivia</b>. Acabamos de abrir el <b>Sistema TIBolivia</b>, pensado para {r.Para}:</p>
                        <ul>
                        {lista}
                          <li>Caja, compras, inventario por sucursal y reportes, desde la computadora o el celular.</li>
                          <li>Si lo necesita, <b>cobro con QR</b> confirmado por el banco y <b>facturación SIAT</b>: no paga por ellos hasta que funcionan.</li>
                        </ul>
                        """ + destacado + precios
                        + BotonRegistro("Probar gratis 15 días") + $"""
                        <p style="font-size:14px;color:#6b7280;">El registro toma unos minutos: le enviamos un código a su correo y el sistema crea su empresa de prueba.
                        Antes, si quiere, mire <a href="{UrlPaginaSistema}">cómo funciona</a> y la <a href="{UrlGuiaSistema}">guía con videos</a>.</p>
                        """ + """
                        {{BotonesContacto}}
                        """ + firma)),
                    new(4, await CorreoVigenteAsync(db, $"CRM {r.Clave} 2 · Seguimiento", "Re: " + r.Asunto,
                        """
                        <p>Estimados de {{Empresa}}:</p>
                        <p>Retomo mi correo sobre el Sistema TIBolivia. La prueba es gratis por 15 días y la hacen con sus propios productos:
                        si al terminar no les sirve, no pagan nada. Si prefieren que lo configuremos juntos, respondan este correo y coordinamos una llamada corta.</p>
                        """ + destacado + precios + BotonRegistro("Crear mi empresa de prueba") + """
                        <p>Si no es el momento, me lo indican y no les vuelvo a escribir.</p>
                        {{BotonesContacto}}
                        """ + firma)),
                    new(3, await TareaVigenteAsync(db, $"CRM {r.Clave} 3 · Llamada (tarea)", $"Llamar a {{{{Empresa}}}} por la prueba gratis del Sistema TIBolivia",
                        $"Guion: \"Buenos días, soy {{{{Comercial}}}} de TIBolivia. Les escribimos sobre el Sistema TIBolivia para {r.Para}, que pueden probar gratis 15 días. ¿Qué usan hoy para vender y controlar el inventario?\" " +
                        $"Si le interesa, ayúdele a registrarse en {UrlRegistroCrm} durante la llamada.")),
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
