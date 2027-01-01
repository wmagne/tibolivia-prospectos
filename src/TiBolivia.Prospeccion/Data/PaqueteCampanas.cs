using Microsoft.EntityFrameworkCore;
using TiBolivia.Prospeccion.Domain;

namespace TiBolivia.Prospeccion.Data;

/// <summary>
/// Campañas comerciales de TI Bolivia listas para usar. Se agregan al iniciar el sistema solo si no
/// existen (se buscan por nombre), así que no pisan cambios hechos desde la interfaz.
/// Las campañas se crean INACTIVAS: revise los textos y actívelas desde "Campañas".
/// </summary>
public static partial class PaqueteCampanas
{
    private record PasoDef(int DiasEspera, Plantilla Plantilla);

    public static async Task AplicarAsync(AppDbContext db)
    {
        // ---------- Servicios ----------
        var farmacias = await ServicioAsync(db, "Sistema para farmacias",
            "Sistema web para farmacias y cadenas: ventas con facturación electrónica SIAT, control de stock por sucursal, " +
            "alertas de productos por vencer y stock mínimo, compras a proveedores, caja, cobro con QR y reportes de ganancias.");
        var siat = await ServicioAsync(db, "Facturación electrónica SIAT",
            "Emisión de facturas electrónicas en línea integrada con Impuestos Nacionales, con inventario, caja y reportes.");
        var software = await ServicioAsync(db, "Desarrollo de software a medida",
            "Sistemas web y móviles diseñados para los procesos de su empresa: ventas, inventarios, cobranzas, RR.HH. y más.");

        // ---------- Campaña 1: Sistema para farmacias ----------
        await CampanaAsync(db, "Farmacias: sistema de gestión y facturación",
            "5 contactos en 12 días para farmacias y cadenas farmacéuticas. Público: propietarios y administradores.",
            farmacias,
            [
                new(0, await CorreoAsync(db, "Farmacias 1 · Presentación",
                    "{{Empresa}}: menos vencimientos y facturación SIAT sin complicaciones",
                    """
                    <p>Hola {{Nombre}},</p>
                    <p>Le escribo de <b>TI Bolivia</b>. Trabajamos con farmacias que querían dejar atrás tres problemas muy comunes:</p>
                    <ul>
                      <li>Medicamentos que <b>se vencen en el estante</b> sin que nadie lo note a tiempo.</li>
                      <li><b>Stock descuadrado</b> entre sucursales, kardex y lo que realmente hay.</li>
                      <li>La <b>facturación electrónica SIAT</b> que demora la atención en mostrador.</li>
                    </ul>
                    <p>Nuestro <b>sistema para farmacias</b> resuelve los tres en una sola plataforma web, desde cualquier computadora o sucursal.</p>
                    <p>¿Le parece si le muestro cómo funcionaría en {{Empresa}}? Son 20 minutos, por videollamada o en su farmacia.</p>
                    <p>Saludos,<br>{{Comercial}}<br>TI Bolivia<br>{{EmailComercial}}</p>
                    """)),
                new(2, await WhatsAppAsync(db, "Farmacias 2 · WhatsApp seguimiento",
                    "Hola {{Nombre}}, le escribimos de TI Bolivia. Le enviamos un correo sobre nuestro sistema para farmacias: alertas de vencimiento, stock por sucursal y facturación SIAT. ¿Le gustaría ver una demostración de 20 minutos? Responda BAJA si no desea recibir más mensajes.",
                    "farmacia_seguimiento", "{{Nombre}}")),
                new(2, await CorreoAsync(db, "Farmacias 3 · Funciones y beneficios",
                    "Lo que su farmacia controla con nuestro sistema",
                    """
                    <p>Hola {{Nombre}},</p>
                    <p>Le comparto en concreto lo que incluye el sistema para farmacias de TI Bolivia:</p>
                    <table cellpadding="6" style="border-collapse:collapse">
                      <tr><td>💊</td><td><b>Ventas y facturación electrónica SIAT</b> en línea, con proformas, descuentos y devoluciones.</td></tr>
                      <tr><td>⏰</td><td><b>Alertas de productos por vencer</b> y de stock mínimo o agotado, directo en el panel.</td></tr>
                      <tr><td>🏬</td><td><b>Varias sucursales</b>: stock por sucursal, traspasos entre almacenes y kardex por producto.</td></tr>
                      <tr><td>🧾</td><td><b>Compras a proveedores</b>: órdenes de compra, recepción y pagos pendientes.</td></tr>
                      <tr><td>💵</td><td><b>Caja y cobros</b>: apertura y cierre de caja por usuario, cobro con QR y transferencias.</td></tr>
                      <tr><td>📊</td><td><b>Reportes</b> de ventas, ganancias, inversión en inventario y clientes, en PDF y Excel.</td></tr>
                      <tr><td>🎂</td><td><b>Fidelización</b>: clientes, médicos y recordatorios de cumpleaños para promociones.</td></tr>
                    </table>
                    <p>Cada usuario tiene permisos según su rol (cajero, farmacéutico, administrador) y todo queda registrado en una bitácora.</p>
                    <p>¿Agendamos la demostración? Puede responder este correo con el día y la hora que le acomode.</p>
                    <p>Saludos,<br>{{Comercial}}<br>TI Bolivia</p>
                    """)),
                new(3, await CorreoAsync(db, "Farmacias 4 · Invitación a demostración",
                    "{{Nombre}}, ¿vemos su inventario funcionando en el sistema?",
                    """
                    <p>Hola {{Nombre}},</p>
                    <p>Una propuesta concreta: en la demostración cargamos algunos productos reales de {{Empresa}} para que vea
                    cómo quedarían sus alertas de vencimiento, su stock y una venta con factura electrónica.</p>
                    <p>Además le explicamos cómo es la <b>migración de sus datos actuales</b> (Excel u otro sistema) y la
                    <b>capacitación</b> de su personal, para que el cambio no afecte la atención.</p>
                    <p>Solo responda este correo o escríbame por WhatsApp y coordinamos.</p>
                    <p>Saludos,<br>{{Comercial}}<br>TI Bolivia</p>
                    """)),
                new(5, await CorreoAsync(db, "Farmacias 5 · Último contacto",
                    "¿Lo dejamos para más adelante, {{Nombre}}?",
                    """
                    <p>Hola {{Nombre}},</p>
                    <p>No quiero llenar su bandeja, así que este es mi último correo por ahora.</p>
                    <p>Si en algún momento quiere ordenar el inventario o la facturación de {{Empresa}}, responda este mensaje
                    y le preparo la demostración. Con gusto le atendemos.</p>
                    <p>Saludos,<br>{{Comercial}}<br>TI Bolivia</p>
                    """)),
            ]);

        // ---------- Campaña 2: Facturación electrónica SIAT ----------
        await CampanaAsync(db, "Comercios: facturación electrónica SIAT",
            "4 contactos en 10 días para comercios, distribuidoras y empresas de servicios que deben facturar en línea.",
            siat,
            [
                new(0, await CorreoAsync(db, "SIAT 1 · Presentación",
                    "{{Empresa}}: facturación electrónica en línea, sin dolores de cabeza",
                    """
                    <p>Hola {{Nombre}},</p>
                    <p>Soy {{Comercial}} de <b>TI Bolivia</b>. Ayudamos a empresas a cumplir con la <b>facturación electrónica en línea del SIAT</b>
                    con un sistema que además ordena sus ventas, inventario y caja.</p>
                    <ul>
                      <li>Facturas emitidas en segundos, desde la computadora o el celular.</li>
                      <li>Anulaciones, notas y reportes de facturación listos para su contador.</li>
                      <li>Control de stock y caja en el mismo sistema.</li>
                    </ul>
                    <p>¿Cómo factura hoy {{Empresa}}? Si me cuenta, le digo en 15 minutos qué le conviene.</p>
                    <p>Saludos,<br>{{Comercial}}<br>TI Bolivia<br>{{EmailComercial}}</p>
                    """)),
                new(2, await WhatsAppAsync(db, "SIAT 2 · WhatsApp seguimiento",
                    "Hola {{Nombre}}, le escribimos de TI Bolivia sobre la facturación electrónica para {{Empresa}}. ¿Tiene 15 minutos esta semana para resolver sus dudas sin compromiso? Responda BAJA si no desea recibir más mensajes.",
                    "siat_seguimiento", "{{Nombre}},{{Empresa}}")),
                new(3, await CorreoAsync(db, "SIAT 3 · Errores comunes",
                    "3 errores frecuentes con la factura electrónica (y cómo evitarlos)",
                    """
                    <p>Hola {{Nombre}},</p>
                    <p>Estos son los problemas que más vemos en empresas que recién empiezan a facturar en línea:</p>
                    <ol>
                      <li><b>Caídas o demoras</b> al emitir que hacen esperar al cliente.</li>
                      <li><b>Datos de productos y clientes desordenados</b>, que generan facturas con errores y anulaciones.</li>
                      <li><b>Reportes manuales</b> para el contador, armados a fin de mes en Excel.</li>
                    </ol>
                    <p>Nuestro sistema está pensado para evitar los tres. Si quiere, se lo muestro con un ejemplo de su rubro, {{Rubro}}.</p>
                    <p>Saludos,<br>{{Comercial}}<br>TI Bolivia</p>
                    """)),
                new(5, await CorreoAsync(db, "SIAT 4 · Último contacto",
                    "¿Seguimos en contacto, {{Nombre}}?",
                    """
                    <p>Hola {{Nombre}},</p>
                    <p>Este es mi último correo por ahora. Cuando {{Empresa}} necesite apoyo con la facturación electrónica,
                    responda este mensaje y le atendemos de inmediato.</p>
                    <p>Saludos,<br>{{Comercial}}<br>TI Bolivia</p>
                    """)),
            ]);

        // ---------- Campaña 3: Software a medida ----------
        await CampanaAsync(db, "Empresas: software a medida",
            "4 contactos en 12 días para medianas empresas con procesos en Excel o papel.",
            software,
            [
                new(0, await CorreoAsync(db, "Software 1 · Presentación",
                    "¿Qué proceso de {{Empresa}} sigue en Excel?",
                    """
                    <p>Hola {{Nombre}},</p>
                    <p>Soy {{Comercial}} de <b>TI Bolivia</b>. Desarrollamos <b>sistemas a medida</b> para empresas que crecieron
                    y hoy dependen de planillas Excel, cuadernos o grupos de WhatsApp para coordinar su trabajo.</p>
                    <p>Algunos ejemplos de lo que automatizamos: pedidos y ventas, inventarios, cobranzas, rutas de distribución,
                    control de personal y reportes para gerencia.</p>
                    <p>¿Hay algún proceso en {{Empresa}} que le quite tiempo cada semana? Cuénteme y le propongo una solución.</p>
                    <p>Saludos,<br>{{Comercial}}<br>TI Bolivia<br>{{EmailComercial}}</p>
                    """)),
                new(3, await WhatsAppAsync(db, "Software 2 · WhatsApp seguimiento",
                    "Hola {{Nombre}}, de TI Bolivia. ¿Hay algún proceso en {{Empresa}} que hoy se haga en Excel o papel y le gustaría automatizar? Podemos conversarlo sin compromiso. Responda BAJA si no desea recibir más mensajes.",
                    "software_seguimiento", "{{Nombre}},{{Empresa}}")),
                new(4, await CorreoAsync(db, "Software 3 · Cómo trabajamos",
                    "Así trabajamos un proyecto de software (sin sorpresas)",
                    """
                    <p>Hola {{Nombre}},</p>
                    <p>Muchas empresas temen que un sistema a medida sea caro, lento o que nunca se termine. Por eso trabajamos así:</p>
                    <ol>
                      <li><b>Reunión de diagnóstico</b> sin costo para entender su proceso.</li>
                      <li><b>Propuesta por etapas</b> con alcance, tiempos y precio cerrado por etapa.</li>
                      <li><b>Entregas parciales</b> que su equipo usa desde las primeras semanas.</li>
                      <li><b>Capacitación y soporte</b> después de la puesta en marcha.</li>
                    </ol>
                    <p>¿Agendamos el diagnóstico? Responda este correo con su disponibilidad.</p>
                    <p>Saludos,<br>{{Comercial}}<br>TI Bolivia</p>
                    """)),
                new(5, await CorreoAsync(db, "Software 4 · Último contacto",
                    "Quedo atento, {{Nombre}}",
                    """
                    <p>Hola {{Nombre}},</p>
                    <p>Cierro aquí mis mensajes para no molestarle. Si más adelante quiere automatizar algún proceso de {{Empresa}},
                    responda este correo y conversamos.</p>
                    <p>Saludos,<br>{{Comercial}}<br>TI Bolivia</p>
                    """)),
            ]);

        await CampanasSantaCruzAsync(db);
        await PublicidadPorRubroAsync(db, software);
        await TelefonoPorRubroAsync(db, software);
        await PlanNegocioAsync(db);
        await WhatsAppConPermisoAsync(db, software);
        await CampanasPorRubroNuevoAsync(db);
        await ServiciosDelSitioWebAsync(db);
        await SistemaTiboliviaAsync(db);
        await SistemaPorWhatsAppAsync(db);
        await LlamadasSistemaTibAsync(db);
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Campañas basadas en la estrategia comercial de TIBolivia (documento "Base de prospectos y estrategia comercial"):
    /// WhatsApp personalizado (tarea manual) → correo con propuesta → seguimiento → llamada → cierre.
    /// </summary>
    private static async Task CampanasSantaCruzAsync(AppDbContext db)
    {
        var apps = await ServicioAsync(db, "Apps móviles y CRM",
            "Apps de pedidos, reservas o citas y CRM para ordenar clientes y ventas que hoy llegan por WhatsApp o Excel.");
        var correo = await ServicioAsync(db, "Correo corporativo con dominio propio",
            "Correo profesional con el dominio de su empresa (nombre@suempresa.com), configurado y administrado por TIBolivia.");
        await ServicioAsync(db, "Outsourcing de sistemas (área de TI)",
            "TIBolivia como el área de sistemas de su empresa por una cuota mensual fija: soporte, correo, web y desarrollo.");
        var logistica = await ServicioAsync(db, "Sistemas de logística",
            "Control de flota, rastreo de envíos con portal para clientes, almacenes e inventario, rutas y despacho.");

        const string firma = "<p>Saludos cordiales,<br>{{Comercial}} · TIBolivia<br>{{EmailComercial}} · {{TelefonoComercial}}</p>";
        var waPresentacion = await TareaAsync(db, "Santa Cruz 1 · WhatsApp personalizado (tarea)",
            "Enviar WhatsApp de presentación a {{Empresa}}",
            "Buenos días, le saluda {{Comercial}} de TIBolivia, empresa cruceña de desarrollo de software. Ayudamos a empresas como {{Empresa}} con {{Necesidad}}. ¿Le puedo enviar una propuesta corta o agendar 30 minutos de diagnóstico sin costo?");
        var waSeguimiento = await TareaAsync(db, "Santa Cruz 3 · WhatsApp de seguimiento (tarea)",
            "WhatsApp de seguimiento a {{Empresa}} con un dato útil",
            "Hola, le escribo nuevamente de TIBolivia. En empresas de su rubro, gran parte de los pedidos y consultas llegan por WhatsApp y se pierden en el chat; con {{Necesidad}} quedan ordenados y medibles. ¿Le muestro en 30 minutos cómo funcionaría en {{Empresa}}?");
        var llamada = await TareaAsync(db, "Santa Cruz 4 · Llamada a gerencia (tarea)",
            "Llamar a {{Empresa}} y pedir hablar con gerencia o administración",
            "Guion: \"Buenos días, soy {{Comercial}} de TIBolivia. Les enviamos una propuesta sobre {{Necesidad}}. ¿Con quién puedo coordinar un diagnóstico gratuito de 30 minutos?\" Registre el resultado y agende el siguiente paso.");

        await CampanaAsync(db, "Santa Cruz: diagnóstico gratuito (estrategia comercial)",
            "Cadencia de 3 semanas del plan comercial: WhatsApp personalizado, correo con propuesta, seguimiento, llamada y cierre. Para la base de Santa Cruz.",
            apps,
            [
                new(0, waPresentacion),
                new(1, await CorreoAsync(db, "Santa Cruz 2 · Correo con propuesta",
                    "{{Empresa}}: menos tiempo en WhatsApp y Excel, más ventas",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Soy {{Comercial}}, de <b>TIBolivia</b> (Santa Cruz). Desarrollamos aplicaciones móviles, sistemas a medida y CRM,
                    administramos correo corporativo con dominio propio y podemos ser el área de sistemas de su empresa por una cuota mensual fija.</p>
                    <p>Para {{Empresa}} vemos una oportunidad concreta: <b>{{Necesidad}}</b>.</p>
                    <p>Les ofrezco un <b>diagnóstico gratuito de 30 minutos</b>, presencial o por videollamada, para identificar qué procesos conviene automatizar primero.
                    Puede responder este correo con el día y la hora que le acomoden.</p>
                    """ + firma)),
                new(6, waSeguimiento),
                new(7, llamada),
                new(7, await CorreoAsync(db, "Santa Cruz 5 · Cierre del ciclo",
                    "¿Lo retomamos más adelante?",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Este es mi último mensaje por ahora para no llenar su bandeja. Si más adelante quieren revisar {{Necesidad}},
                    respondan este correo y coordinamos el diagnóstico gratuito.</p>
                    """ + firma)),
            ]);

        await CampanaAsync(db, "Logística: control de flota, envíos y almacenes",
            "Para transporte, courier, agencias aduaneras, almacenes y distribuidoras. WhatsApp personalizado, 2 correos, llamada y cierre.",
            logistica,
            [
                new(0, waPresentacion),
                new(1, await CorreoAsync(db, "Logística 2 · Presentación",
                    "{{Empresa}}: sus clientes preguntan \"¿dónde está mi envío?\"",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Soy {{Comercial}}, de <b>TIBolivia</b>. Desarrollamos <b>sistemas de logística a medida</b> para empresas de Santa Cruz:</p>
                    <ul>
                      <li><b>Rastreo de envíos</b> con portal o app para que el cliente consulte el estado sin llamar.</li>
                      <li><b>Control de flota</b>: viajes, choferes, mantenimiento y combustible.</li>
                      <li><b>Almacenes e inventario</b>: entradas, salidas y ubicación de la mercadería.</li>
                      <li><b>Despacho y rutas</b> con guías y comprobantes digitales.</li>
                    </ul>
                    <p>Para {{Empresa}} pensamos en: <b>{{Necesidad}}</b>. ¿Coordinamos un diagnóstico gratuito de 30 minutos?</p>
                    """ + firma)),
                new(5, await CorreoAsync(db, "Logística 3 · Cómo trabajamos",
                    "Un sistema de logística por etapas, sin parar su operación",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Sabemos que en logística no se puede detener la operación para cambiar de sistema. Por eso trabajamos <b>por etapas</b>:
                    primero lo que más tiempo les quita (por ejemplo, el rastreo para clientes), con capacitación al personal y soporte local en Santa Cruz.</p>
                    <p>¿Les parece si conversamos 30 minutos esta semana?</p>
                    """ + firma)),
                new(4, llamada),
                new(7, await CorreoAsync(db, "Logística 4 · Cierre del ciclo",
                    "Quedamos atentos, {{Empresa}}",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Cierro aquí mis mensajes para no molestarles. Cuando quieran ordenar envíos, flota o almacenes, respondan este correo y les atendemos.</p>
                    """ + firma)),
            ]);

        await CampanaAsync(db, "Correo corporativo (empresas que usan Gmail o Hotmail)",
            "Venta rápida de ticket bajo para empresas que atienden con correo gratuito. Puerta de entrada a soporte, web y CRM.",
            correo,
            [
                new(0, await CorreoAsync(db, "Correo corporativo 1 · Presentación",
                    "{{Empresa}}: su correo con el dominio de su empresa",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Vimos que atienden a sus clientes con un correo gratuito (Gmail o Hotmail). Un correo con su propio dominio
                    (por ejemplo, <b>ventas@suempresa.com</b>) transmite confianza, evita que sus mensajes lleguen a spam y deja las cuentas a nombre de la empresa,
                    no de una persona.</p>
                    <p>En <b>TIBolivia</b> lo configuramos y administramos por ustedes, incluida la migración de los correos actuales.
                    ¿Les envío una cotización?</p>
                    """ + firma)),
                new(2, waPresentacion),
                new(4, await CorreoAsync(db, "Correo corporativo 2 · Seguimiento",
                    "¿Le preparamos la cotización del correo corporativo?",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Solo para saber si les interesa la cotización del correo con su dominio. Si ya tienen dominio web, el cambio se hace en pocos días
                    y sin perder sus correos actuales.</p>
                    """ + firma)),
                new(5, llamada),
            ]);
    }

    /// <summary>
    /// Publicidad por correo: el mismo envío sirve para todos los rubros porque el titular, el párrafo y los
    /// beneficios se eligen según el rubro de cada prospecto ({{TitularRubro}}, {{PropuestaRubro}}, {{BeneficiosRubro}}).
    /// </summary>
    private static async Task PublicidadPorRubroAsync(AppDbContext db, Servicio software)
    {
        const string firma = "<p style=\"margin-top:20px;\">Saludos cordiales,<br><b>{{Comercial}}</b> · TIBolivia<br>{{EmailComercial}} · {{TelefonoComercial}}</p>";

        await CampanaAsync(db, "Publicidad por rubro (correo)",
            "3 correos con diseño en 10 días. El mensaje se adapta solo al rubro de cada empresa. Solo correo: inscriba prospectos con email.",
            software,
            [
                new(0, await CorreoAsync(db, "Publicidad 1 · Presentación por rubro",
                    "{{Empresa}}: {{TitularRubro}}",
                    """
                    <h2 style="color:#0d47a1;font-size:22px;margin:0 0 16px;">{{TitularRubro}}</h2>
                    <p>Estimados de {{Empresa}}:</p>
                    <p>{{PropuestaRubro}} En <b>TIBolivia</b>, empresa cruceña de desarrollo de software, lo hacemos realidad con sistemas a su medida.</p>
                    <p>Para {{Empresa}} vemos una oportunidad concreta: <b>{{Necesidad}}</b>.</p>
                    {{BeneficiosRubro}}
                    <p style="background:#e8f1fb;border-left:4px solid #1565c0;padding:12px 16px;border-radius:4px;">
                    <b>Diagnóstico gratuito de 30 minutos</b>, presencial en Santa Cruz o por videollamada: revisamos sus procesos y le decimos qué conviene automatizar primero. Sin compromiso.</p>
                    {{BotonesContacto}}
                    """ + firma)),
                new(4, await CorreoAsync(db, "Publicidad 2 · Cómo trabajamos",
                    "¿Cómo sería un sistema para {{Empresa}}?",
                    """
                    <h2 style="color:#0d47a1;font-size:22px;margin:0 0 16px;">Por etapas, sin detener su operación</h2>
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Hace unos días les escribí sobre <b>{{Necesidad}}</b>. Así trabajamos en TIBolivia:</p>
                    <table role="presentation" cellpadding="0" cellspacing="0" style="margin:12px 0 16px;">
                      <tr><td style="padding:6px 12px 6px 0;vertical-align:top;font-weight:bold;color:#1565c0;">1.</td><td style="padding:6px 0;"><b>Diagnóstico gratuito</b>: entendemos cómo trabajan hoy.</td></tr>
                      <tr><td style="padding:6px 12px 6px 0;vertical-align:top;font-weight:bold;color:#1565c0;">2.</td><td style="padding:6px 0;"><b>Propuesta clara</b>: alcance, plazo y costo, empezando por lo que más tiempo les quita.</td></tr>
                      <tr><td style="padding:6px 12px 6px 0;vertical-align:top;font-weight:bold;color:#1565c0;">3.</td><td style="padding:6px 0;"><b>Entregas cortas</b>: ven avances reales cada pocas semanas.</td></tr>
                      <tr><td style="padding:6px 12px 6px 0;vertical-align:top;font-weight:bold;color:#1565c0;">4.</td><td style="padding:6px 0;"><b>Capacitación y soporte local</b> en Santa Cruz.</td></tr>
                    </table>
                    <p>¿Les parece si conversamos 30 minutos esta semana?</p>
                    {{BotonesContacto}}
                    """ + firma)),
                new(6, await CorreoAsync(db, "Publicidad 3 · Cierre",
                    "Quedamos atentos, {{Empresa}}",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Este es mi último mensaje por ahora para no llenar su bandeja. Si más adelante quieren revisar <b>{{Necesidad}}</b>,
                    el diagnóstico gratuito sigue en pie: respondan este correo o escríbanme por WhatsApp.</p>
                    {{BotonesContacto}}
                    """ + firma)),
            ]);
    }

    /// <summary>
    /// Prospectos sin correo: el sistema arma las tareas con el mensaje listo (según el rubro) y el comercial
    /// lo envía desde su celular con un clic, o llama. Se crean ACTIVAS porque no envían nada por sí solas.
    /// </summary>
    private static async Task TelefonoPorRubroAsync(AppDbContext db, Servicio software)
    {
        await CampanaAsync(db, "WhatsApp por rubro (envío manual)",
            "Para empresas con celular y sin correo. Cada día aparecen en \"Tareas\" los WhatsApp del día con el texto listo: botón WhatsApp, revisar y enviar desde su celular.",
            software,
            [
                new(0, await TareaAsync(db, "WhatsApp 1 · Presentación por rubro (tarea)",
                    "Enviar WhatsApp de presentación a {{Empresa}}",
                    "Buenos días, le saluda {{Comercial}} de TIBolivia, empresa boliviana de desarrollo de software. {{PropuestaRubro}} Para {{Empresa}} pensamos en {{Necesidad}}. ¿Le puedo enviar una propuesta corta o agendar 30 minutos de diagnóstico sin costo?")),
                new(3, await TareaAsync(db, "WhatsApp 2 · Seguimiento por rubro (tarea)",
                    "WhatsApp de seguimiento a {{Empresa}}",
                    "Hola, le escribo nuevamente de TIBolivia. {{TitularRubro}}: eso es lo que logramos con sistemas a medida para empresas como {{Empresa}}. ¿Le parece si conversamos 30 minutos esta semana, sin costo ni compromiso?")),
            ], activa: true);

        await CampanaAsync(db, "Llamadas por rubro (teléfono fijo)",
            "Para empresas que solo tienen teléfono fijo. El objetivo de la llamada es conseguir el correo o celular del encargado y agendar el diagnóstico gratuito.",
            software,
            [
                new(0, await TareaAsync(db, "Llamada 1 · Presentación por rubro (tarea)",
                    "Llamar a {{Empresa}} (presentación)",
                    "Guion: \"Buenos días, soy {{Comercial}} de TIBolivia, empresa de desarrollo de software. {{PropuestaRubro}} ¿Con quién puedo hablar sobre sistemas o tecnología?\" Ofrezca el diagnóstico gratuito de 30 minutos ({{Necesidad}}). Pida el correo o el celular del encargado y regístrelo en la ficha para enviarle la propuesta.")),
                new(5, await TareaAsync(db, "Llamada 2 · Segundo intento (tarea)",
                    "Volver a llamar a {{Empresa}}",
                    "Segundo intento. Si no contestan o no hay interés, registre el resultado y cierre la tarea. Si consiguió un correo, edítelo en la ficha e inscríbala en \"Publicidad por rubro (correo)\".")),
            ], activa: true);
    }

    public const string CampanaLlamadasSistemaTib = "Llamadas Sistema TIB (teléfono fijo)";

    /// <summary>
    /// Empresas con solo teléfono fijo de los rubros donde el Sistema TIB ya sirve (tiendas, restaurantes, farmacias,
    /// ferreterías, hoteles, colegios, talleres, peluquerías, gimnasios). Sin esta campaña nadie las llamaba: la regla general de
    /// llamadas deja afuera lo que reclaman las campañas específicas, y las de esos rubros son de correo o celular.
    /// Guion revisado por la coordinadora el 27/12/2026: sin factura (es un módulo aparte y todavía no emite), la nota del
    /// período gratis se dice siempre, y la carga gratis sale del guion al llenarse los 20 cupos o el 16/01/2027.
    /// Funerarias e inmobiliarias quedan afuera: no hay módulo de funerarias y el de inmobiliarias no va gratis.
    /// </summary>
    private static async Task LlamadasSistemaTibAsync(AppDbContext db)
    {
        var sistema = await ServicioAsync(db, "Sistema TIBolivia (CRM): prueba gratis", "");
        await CampanaAsync(db, CampanaLlamadasSistemaTib,
            "Para empresas con solo teléfono fijo de rubros donde el Sistema TIB ya sirve. El objetivo es conseguir el celular o el correo del encargado, con permiso para escribirle.",
            sistema,
            [
                new(0, await TareaAsync(db, "Llamada Sistema TIB 1 · Presentación (tarea)",
                    "Llamar a {{Empresa}} (Sistema TIB gratis)",
                    "Guion: \"Buenos días, le habla {{Comercial}} de TIBolivia, de Santa Cruz. Tenemos el Sistema TIB, un sistema de ventas que {{Empresa}} puede empezar a usar gratis: ventas, inventario y cobro con QR. TIBolivia se reserva el derecho de definir el tiempo del período gratis. Y hasta el 15 de enero, a los primeros 20 negocios que nos manden su lista, les cargamos gratis sus productos. ¿Con quién puedo hablar sobre el sistema de ventas?\" Antes de la jornada, confirme con Campaña cuántos cupos de carga gratis quedan; si no quedan, no la mencione. Si preguntan por factura: \"la facturación es un módulo aparte; le averiguo y le aviso\", sin fecha ni precio. Pida el celular (WhatsApp) o el correo del encargado, con permiso para escribirle, y anótelo en la ficha.")),
                new(5, await TareaAsync(db, "Llamada Sistema TIB 2 · Segundo intento (tarea)",
                    "Volver a llamar a {{Empresa}} (Sistema TIB)",
                    "Segundo intento. Si consiguió el celular, inscríbala en \"WhatsApp por rubro (envío manual)\"; si consiguió el correo, en \"Publicidad por rubro (correo)\". Si no contestan o no hay interés, registre el resultado y cierre la tarea.")),
            ], activa: true);
    }

    /// <summary>
    /// Plan de negocio (oct. 2026): Línea 1 salud digital (piloto para consultorios) y Línea 2 formación digital
    /// (talleres para empresas y aliados). Mensajes W1, W2, E1, E2 y E3 del plan.
    /// </summary>
    private static async Task PlanNegocioAsync(AppDbContext db)
    {
        var salud = await ServicioAsync(db, "Sistema para consultorios (salud digital)",
            "Ficha del paciente e historial de consultas, informes legibles (ecografía, laboratorio, consulta) en PDF, agenda con recordatorio por WhatsApp y respaldo en la nube. Suscripción mensual.");
        var formacion = await ServicioAsync(db, "Formación digital práctica",
            "Talleres de 8 a 12 horas, prácticos y con casos reales: IA aplicada al trabajo, Excel para pymes, ciberseguridad básica y digitalización para profesionales de salud.");
        const string firma = "<p>Saludos cordiales,<br><b>{{Comercial}}</b> · TIBolivia<br>{{EmailComercial}} · {{TelefonoComercial}}</p>";

        await CampanaAsync(db, "Salud digital: piloto para consultorios",
            "Plan de negocio, Línea 1. Consultorios, centros de ecografía, odontólogos y clínicas de 1 a 5 profesionales: WhatsApp W1 y correo E1, y a los 4 días WhatsApp W2 y correo E3.",
            salud,
            [
                new(0, await CorreoAsync(db, "Salud 1 · E1 Informes y agenda para su consultorio",
                    "Informes legibles y agenda automática para su consultorio",
                    """
                    <h2 style="color:#0d47a1;font-size:22px;margin:0 0 16px;">Menos papeles, más tiempo para sus pacientes</h2>
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Soy {{Comercial}}, de <b>TIBolivia</b>. Trabajamos con profesionales de salud de Santa Cruz para reducir el tiempo que pierden en papeles.</p>
                    <p>Nuestro sistema permite:</p>
                    <ul>
                      <li>Generar <b>informes</b> (ecografía, consulta, laboratorio) claros, en PDF o impresos.</li>
                      <li><b>Recordar las citas</b> a los pacientes por WhatsApp.</li>
                      <li>Guardar el <b>historial de cada paciente</b> con respaldo seguro en la nube.</li>
                    </ul>
                    <p style="background:#e8f1fb;border-left:4px solid #1565c0;padding:12px 16px;border-radius:4px;">
                    Estamos abriendo <b>2 lugares para un piloto gratuito de 30 días</b>. ¿Podemos coordinar una demostración de 10 minutos?</p>
                    {{BotonesContacto}}
                    """ + firma)),
                new(0, await TareaAsync(db, "Salud 2 · W1 WhatsApp primer contacto (tarea)",
                    "Enviar WhatsApp W1 (piloto consultorio) a {{Empresa}}",
                    "Buenos días. Soy {{Comercial}}, de TIBolivia, empresa cruceña de tecnología. Ayudamos a consultorios a tener informes digitales legibles, agenda con recordatorio automático por WhatsApp e historial de pacientes en la nube. Estamos eligiendo 2 consultorios para un piloto sin costo este mes. ¿Le puedo mostrar en 10 minutos cómo funciona?")),
                new(4, await TareaAsync(db, "Salud 3 · W2 WhatsApp seguimiento (tarea)",
                    "Enviar WhatsApp W2 de seguimiento a {{Empresa}}",
                    "Le escribo de nuevo de TIBolivia por el piloto de informes y agenda digital para {{Empresa}}. Me quedan pocos lugares esta semana. ¿Le queda bien una demo corta de 10 minutos?")),
                new(0, await CorreoAsync(db, "Salud 4 · E3 Seguimiento",
                    "Re: Informes legibles y agenda automática para su consultorio",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Les escribo brevemente para retomar mi correo anterior sobre el <b>piloto gratuito</b> de informes digitales y agenda con recordatorios.
                    Si les interesa, coordinamos una demo de 10 minutos en el horario que les acomode. Si no es el momento, me lo indican y no les vuelvo a escribir.</p>
                    {{BotonesContacto}}
                    """ + firma)),
            ], activa: true);

        await CampanaAsync(db, "Formación digital: talleres para empresas y aliados",
            "Plan de negocio, Línea 2. CAINCO, UPSA–CENACE, INFOCAL y empresas de 10 a 100 empleados: correo E2 y llamada, y a los 2 días correo E3.",
            formacion,
            [
                new(0, await CorreoAsync(db, "Formación 1 · E2 Talleres para su equipo",
                    "Capacitación práctica en IA y herramientas digitales para su equipo",
                    """
                    <h2 style="color:#0d47a1;font-size:22px;margin:0 0 16px;">Talleres prácticos: resultados aplicables al día siguiente</h2>
                    <p>Estimados señores de {{Empresa}}:</p>
                    <p>Soy {{Comercial}}, docente universitario y titular de <b>TIBolivia</b>. Ofrecemos talleres de 8 a 12 horas, prácticos y con casos reales del participante:</p>
                    <ul>
                      <li><b>IA aplicada al trabajo diario:</b> redactar, resumir y analizar datos.</li>
                      <li><b>Excel y herramientas de oficina</b> para pymes.</li>
                      <li><b>Ciberseguridad básica</b> para empresas y familias.</li>
                    </ul>
                    <p>Nos interesa organizar un taller para su equipo o sus socios, e incluir becas para jóvenes de bajos recursos. ¿Podemos reunirnos 20 minutos esta semana?</p>
                    {{BotonesContacto}}
                    """ + firma)),
                new(0, await TareaAsync(db, "Formación 2 · Llamada de presentación (tarea)",
                    "Llamar a {{Empresa}} por los talleres de formación",
                    "Guion: \"Buenos días, soy {{Comercial}} de TIBolivia. Les enviamos una propuesta de talleres prácticos de IA aplicada al trabajo, Excel y ciberseguridad para su equipo. ¿Con quién puedo coordinar una reunión de 20 minutos?\" Pida el nombre y correo del responsable de RR.HH. o capacitación.")),
                new(2, await CorreoAsync(db, "Formación 3 · E3 Seguimiento",
                    "Re: Capacitación práctica en IA y herramientas digitales para su equipo",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Les escribo brevemente para retomar mi correo anterior sobre los talleres prácticos para su equipo. Si les interesa, coordinamos una reunión corta
                    en el horario que les acomode. Si no es el momento, me lo indican y no les vuelvo a escribir.</p>
                    {{BotonesContacto}}
                    """ + firma)),
            ], activa: true);
    }

    /// <summary>
    /// WhatsApp automático por la API oficial, solo para prospectos que dieron su permiso (escribieron al número de la empresa).
    /// Usa la plantilla aprobada por Meta "seguimiento_propuesta".
    /// </summary>
    private static async Task WhatsAppConPermisoAsync(AppDbContext db, Servicio software)
    {
        await CampanaAsync(db, "WhatsApp automático (clientes con permiso)",
            "Seguimiento por la API oficial de WhatsApp (+591 64609998) a quienes escribieron o aceptaron recibir mensajes, si pasaron 3 días sin conversación. Plantilla aprobada por Meta.",
            software,
            [
                new(0, await WhatsAppAsync(db, "WhatsApp automático 1 · Seguimiento (plantilla aprobada)",
                    "Hola {{Nombre}}, le escribimos de TI Bolivia. Le enviamos un correo sobre {{Servicio}} para {{Empresa}}. ¿Tiene alguna consulta?",
                    "seguimiento_propuesta", "{{Nombre}},{{Servicio}},{{Empresa}}")),
                new(4, await TareaAsync(db, "WhatsApp automático 2 · Llamada si no respondió (tarea)",
                    "Llamar a {{Empresa}} (no respondió el WhatsApp)",
                    "Le escribimos por WhatsApp y no respondió. Llame y ofrezca el diagnóstico gratuito de 30 minutos ({{Necesidad}}).")),
            ], activa: true);
    }

    /// <summary>
    /// Ofertas por rubro surgidas de la búsqueda diaria de oportunidades: planillas para estudios contables,
    /// sistema para hoteles y cobro de pensiones con QR para colegios. Correo + WhatsApp (tarea) + seguimiento + llamada.
    /// </summary>
    private static async Task CampanasPorRubroNuevoAsync(AppDbContext db)
    {
        const string firma = "<p style=\"margin-top:20px;\">Saludos cordiales,<br><b>{{Comercial}}</b> · TIBolivia<br>{{EmailComercial}} · {{TelefonoComercial}}</p>";
        const string titulo = "<h2 style=\"color:#0d47a1;font-size:22px;margin:0 0 16px;\">";

        var planillas = await ServicioAsync(db, "Sistema de planillas de sueldos",
            "Planillas multiempresa: sueldos, aportes, RC-IVA, archivos para la OVT del Ministerio de Trabajo, aguinaldo, finiquitos y boletas digitales.");
        await CampanaAsync(db, "Estudios contables: sistema de planillas y aguinaldo",
            "Para estudios contables y empresas empleadoras. Correo, WhatsApp (tarea), seguimiento a los 3 días y llamada a los 5.",
            planillas,
            [
                new(0, await CorreoAsync(db, "Planillas 1 · Presentación",
                    "{{Empresa}}: planillas, aportes y aguinaldo sin errores",
                    titulo + "Planillas de todos sus clientes en minutos</h2>" + """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Soy {{Comercial}}, de <b>TIBolivia</b>. Desarrollamos un sistema de <b>planillas de sueldos multiempresa</b> pensado para estudios contables y empresas empleadoras:</p>
                    <ul>
                      <li>Sueldos, aportes y RC-IVA calculados automáticamente.</li>
                      <li>Archivos listos para presentar en la <b>OVT del Ministerio de Trabajo</b>.</li>
                      <li><b>Aguinaldo</b>, finiquitos y boletas de pago digitales.</li>
                      <li>Alertas de vencimientos para que ningún cliente pague multas o intereses.</li>
                    </ul>
                    <p style="background:#e8f1fb;border-left:4px solid #1565c0;padding:12px 16px;border-radius:4px;">Se acerca el aguinaldo: le mostramos el sistema en <b>15 minutos</b> y lo probamos con uno de sus clientes, sin costo.</p>
                    {{BotonesContacto}}
                    """ + firma)),
                new(0, await TareaAsync(db, "Planillas 2 · WhatsApp de presentación (tarea)",
                    "Enviar WhatsApp a {{Empresa}} (sistema de planillas)",
                    "Buenos días, le saluda {{Comercial}} de TIBolivia. Ayudamos a estudios contables a preparar planillas de sueldos, aportes, archivos para la OVT y el aguinaldo en minutos, para todos sus clientes. ¿Le muestro una demo de 15 minutos esta semana?")),
                new(3, await CorreoAsync(db, "Planillas 3 · Seguimiento",
                    "Re: {{Empresa}}: planillas, aportes y aguinaldo sin errores",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Les escribo para retomar mi correo sobre el sistema de planillas. Antes del cierre de año es cuando más tiempo ahorra: aguinaldo, planillas trimestrales y finiquitos.
                    Si les interesa, coordinamos 15 minutos; si no es el momento, me lo indican y no les vuelvo a escribir.</p>
                    {{BotonesContacto}}
                    """ + firma)),
                new(2, await TareaAsync(db, "Planillas 4 · Llamada (tarea)",
                    "Llamar a {{Empresa}} por el sistema de planillas",
                    "Guion: \"Buenos días, soy {{Comercial}} de TIBolivia. Les escribimos sobre un sistema para preparar planillas, aportes y aguinaldo de todos sus clientes. ¿Con quién puedo coordinar una demo de 15 minutos?\"")),
            ], activa: true);

        // Textos aprobados por Waldo el 18/12/2026 (pedido de la sesión «Campaña WhatsApp para CRM»): GRATIS* sin plazo en vez del
        // «piloto de 60 días», y solo lo que el rubro Hotel del CRM hace hoy (docs/HOTELES.md): todavía no hay reservas en línea,
        // envío a Migración ni QR automático en el hotel. Las plantillas usan la versión «Vigente» para que el texto nuevo
        // reemplace al guardado en el servidor; los nombres no cambian, así que nadie recibe de nuevo un paso que ya recibió.
        var hotel = await ServicioAsync(db, "Sistema para hoteles y hostales", DescripcionHoteles);
        hotel.Descripcion = DescripcionHoteles;
        const string notaGratis = "*TIBolivia se reserva el derecho de definir el tiempo del período gratis.";
        await CampanaAsync(db, "Hoteles y hostales: sistema hotelero en la nube",
            "Para hoteles pequeños, hostales, residenciales y apart hoteles. Correo, WhatsApp (tarea), seguimiento a los 4 días y llamada a los 6.",
            hotel,
            [
                new(0, await CorreoVigenteAsync(db, "Hoteles 1 · Presentación",
                    "{{Empresa}}: recepción, reservas y limpieza en un solo sistema",
                    titulo + "Su hotel ordenado desde el celular</h2>" + """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Somos <b>TIB</b>. Con el <b>Sistema TIB</b> manejan su hotel u hostal desde el celular o la computadora:</p>
                    <ul>
                      <li><b>Tablero de habitaciones</b>: libre, reservada, ocupada o en limpieza.</li>
                      <li><b>Reservas con calendario</b>, precio calculado y aviso si la habitación ya está tomada.</li>
                      <li><b>Cuenta del huésped</b> con sus consumos, adelantos y check-out.</li>
                      <li><b>Libro de huéspedes</b>, que se descarga en Excel.</li>
                      <li><b>Reportes de ocupación</b>.</li>
                    </ul>
                    """ + "<p style=\"background:#e8f1fb;border-left:4px solid #1565c0;padding:12px 16px;border-radius:4px;\">Hoy es <b>GRATIS*</b> y no pide tarjeta: " +
                    $"<a href=\"{UrlRegistro("correo", "Hoteles")}\">sistema.tibolivia.com/registro</a></p>\n<p>¿Le mostramos el sistema en 20 minutos?</p>\n" +
                    $"<p style=\"font-size:12px;color:#666;\">{notaGratis}</p>\n" + """
                    {{BotonesContacto}}
                    """ + firma)),
                new(0, await TareaVigenteAsync(db, "Hoteles 2 · WhatsApp de presentación (tarea)",
                    "Enviar WhatsApp a {{Empresa}} (sistema hotelero)",
                    "Buenos días, le escribe el equipo de TIB. Tenemos un sistema para hoteles y hostales: tablero de habitaciones, reservas, cuenta del huésped y libro de huéspedes en Excel. Hoy es GRATIS*. ¿Se lo mostramos en 20 minutos?\n" + notaGratis)),
                new(4, await CorreoVigenteAsync(db, "Hoteles 3 · Seguimiento",
                    "Re: {{Empresa}}: recepción, reservas y limpieza en un solo sistema",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Les escribo para retomar mi correo sobre el sistema para hoteles, que hoy es <b>GRATIS*</b>.
                    Si les interesa, coordinamos 20 minutos; si no es el momento, me lo indican y no les vuelvo a escribir.</p>
                    """ + $"<p style=\"font-size:12px;color:#666;\">{notaGratis}</p>\n" + """
                    {{BotonesContacto}}
                    """ + firma)),
                new(2, await TareaVigenteAsync(db, "Hoteles 4 · Llamada (tarea)",
                    "Llamar a {{Empresa}} por el sistema hotelero",
                    "Guion: \"Buenos días, le llamamos de TIB por un sistema para hoteles: habitaciones, reservas, cuenta del huésped y limpieza. Hoy empieza gratis; TIBolivia define el tiempo del período gratis. ¿Con quién coordino una demostración de 20 minutos?\"")),
            ], activa: true);

        // Texto revisado el 01/01/2027 con la coordinadora (pendiente de la orden de Waldo para instalar): el Facturador no emite la
        // factura del sector educativo (documento sector 11), así que no se promete factura; el «piloto de 2 meses sin costo» ponía
        // plazo al período gratis; WhatsApp es un botón que abre el mensaje escrito, no un envío solo; el recargo por mora nace
        // apagado porque las pensiones privadas las regula el Ministerio cada año; y el QR lo paga la familia desde su banca móvil.
        // Las plantillas usan la versión «Vigente» para reemplazar el texto guardado en el servidor; el nombre de la campaña no
        // cambia, así que no se duplica y nadie recibe de nuevo un paso que ya recibió.
        var colegios = await ServicioAsync(db, "Cobro de pensiones con QR para colegios", DescripcionColegios);
        colegios.Descripcion = DescripcionColegios;
        const string notaGratisColegios = "*TIBolivia se reserva el derecho de definir el tiempo del período gratis.";
        await CampanaAsync(db, "Colegios: cobro de pensiones con QR y factura automática",
            "Para colegios privados, institutos y academias. Correo, WhatsApp (tarea), seguimiento a los 4 días y llamada a los 6.",
            colegios,
            [
                new(0, await CorreoVigenteAsync(db, "Colegios 1 · Presentación",
                    "{{Empresa}}: cobro de pensiones con QR y avisos de cuotas por WhatsApp",
                    titulo + "Pensiones al día, sin filas ni planillas en Excel</h2>" + """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Soy {{Comercial}}, de <b>TIBolivia</b>. Con el <b>Sistema TIB</b> el colegio lleva las pensiones de forma simple:</p>
                    <ul>
                      <li>Cada familia paga con <b>QR</b> desde su banca móvil.</li>
                      <li>El pago queda registrado en la cuenta de cada alumno.</li>
                      <li><b>Inscripciones y mensualidades</b>, cuotas con su vencimiento y reporte de cuotas atrasadas para la dirección.</li>
                      <li>Avise por <b>WhatsApp</b>, con un toque, a las familias con cuotas pendientes.</li>
                    </ul>
                    """ + "<p style=\"background:#e8f1fb;border-left:4px solid #1565c0;padding:12px 16px;border-radius:4px;\">Puede empezar a usar el sistema <b>GRATIS*</b>, a tiempo para la gestión 2027.</p>\n" +
                    $"<p style=\"font-size:12px;color:#666;\">{notaGratisColegios}</p>\n" + """
                    {{BotonesContacto}}
                    """ + firma)),
                new(0, await TareaVigenteAsync(db, "Colegios 2 · WhatsApp de presentación (tarea)",
                    "Enviar WhatsApp a {{Empresa}} (cobro de pensiones con QR)",
                    "Buenos días, le saluda {{Comercial}} de TIBolivia. Ayudamos a colegios a llevar las pensiones: cada familia paga con QR desde su banca móvil, el pago queda en la cuenta del alumno y con un toque avisa por WhatsApp a las familias con cuotas pendientes. Puede empezar GRATIS*. ¿Le mostramos el sistema en 20 minutos?\n" + notaGratisColegios + "\nSi preguntan por factura: «consúltenos», sin prometerla.")),
                new(4, await CorreoVigenteAsync(db, "Colegios 3 · Seguimiento",
                    "Re: {{Empresa}}: cobro de pensiones con QR",
                    """
                    <p>Estimados de {{Empresa}}:</p>
                    <p>Les escribo para retomar mi correo sobre el cobro de pensiones con QR, que pueden empezar a usar <b>GRATIS*</b>. Tenerlo antes de las inscripciones permite empezar el año con todas las familias en el sistema.
                    Si les interesa, coordinamos 20 minutos; si no es el momento, me lo indican y no les vuelvo a escribir.</p>
                    """ + $"<p style=\"font-size:12px;color:#666;\">{notaGratisColegios}</p>\n" + """
                    {{BotonesContacto}}
                    """ + firma)),
                new(2, await TareaVigenteAsync(db, "Colegios 4 · Llamada (tarea)",
                    "Llamar a {{Empresa}} por el cobro de pensiones con QR",
                    "Guion: \"Buenos días, soy {{Comercial}} de TIBolivia. Les escribimos sobre un sistema para llevar inscripciones y mensualidades, con cobro por QR desde la banca móvil de cada familia y avisos por WhatsApp de las cuotas pendientes. Pueden empezar gratis; TIBolivia define el tiempo del período gratis. ¿Con quién de administración puedo coordinar una reunión de 20 minutos?\" Si preguntan por factura: «consúltenos», sin prometerla.")),
            ], activa: true);
    }

    private static async Task<Plantilla> TareaAsync(AppDbContext db, string nombre, string titulo, string texto) =>
        await db.Plantillas.FirstOrDefaultAsync(x => x.Nombre == nombre)
        ?? db.Plantillas.Local.FirstOrDefault(x => x.Nombre == nombre)
        ?? db.Plantillas.Add(new Plantilla { Nombre = nombre, Canal = Canal.Tarea, Asunto = titulo, Cuerpo = texto }).Entity;

    /// <summary>Lo que el sistema hace hoy para colegios (revisado con la coordinadora el 01/01/2027), sin factura electrónica.</summary>
    public const string DescripcionColegios =
        "Cobro de pensiones para colegios: cada familia paga con QR desde su banca móvil, el pago queda en la cuenta del alumno, inscripciones y mensualidades con vencimiento, reporte de cuotas atrasadas y aviso por WhatsApp con un toque. Empieza GRATIS.";

    /// <summary>Lo que el rubro Hotel del CRM hace hoy (docs/HOTELES.md, 18/12/2026), sin promesas que todavía no cumple.</summary>
    public const string DescripcionHoteles =
        "Sistema para hoteles y hostales: tablero de habitaciones, reservas con calendario, cuenta del huésped con consumos y check-out, libro de huéspedes en Excel y reportes de ocupación. Empieza GRATIS.";

    private static async Task<Servicio> ServicioAsync(AppDbContext db, string nombre, string descripcion)
    {
        var s = await db.Servicios.FirstOrDefaultAsync(x => x.Nombre == nombre) ?? db.Servicios.Local.FirstOrDefault(x => x.Nombre == nombre);
        if (s is not null) return s;
        s = new Servicio { Nombre = nombre, Descripcion = descripcion };
        db.Servicios.Add(s);
        return s;
    }

    private static async Task<Plantilla> CorreoAsync(AppDbContext db, string nombre, string asunto, string cuerpo) =>
        await db.Plantillas.FirstOrDefaultAsync(x => x.Nombre == nombre)
        ?? db.Plantillas.Local.FirstOrDefault(x => x.Nombre == nombre)
        ?? db.Plantillas.Add(new Plantilla { Nombre = nombre, Canal = Canal.Email, Asunto = asunto, Cuerpo = cuerpo }).Entity;

    private static async Task<Plantilla> WhatsAppAsync(AppDbContext db, string nombre, string texto, string plantillaMeta, string parametros) =>
        await db.Plantillas.FirstOrDefaultAsync(x => x.Nombre == nombre)
        ?? db.Plantillas.Add(new Plantilla
        {
            Nombre = nombre, Canal = Canal.WhatsApp, Cuerpo = texto,
            WhatsAppPlantillaMeta = plantillaMeta, WhatsAppIdioma = "es", WhatsAppParametros = parametros,
        }).Entity;

    private static async Task CampanaAsync(AppDbContext db, string nombre, string descripcion, Servicio servicio, PasoDef[] pasos, bool activa = false)
    {
        if (await db.Campanas.AnyAsync(c => c.Nombre == nombre) || db.Campanas.Local.Any(c => c.Nombre == nombre)) return;
        db.Campanas.Add(new Campana
        {
            Nombre = nombre,
            Descripcion = descripcion,
            Servicio = servicio,
            Activa = activa,
            Pasos = pasos.Select((p, i) => new PasoCampana
            {
                Orden = i + 1, DiasEspera = p.DiasEspera, Canal = p.Plantilla.Canal, Plantilla = p.Plantilla,
            }).ToList(),
        });
    }
}
