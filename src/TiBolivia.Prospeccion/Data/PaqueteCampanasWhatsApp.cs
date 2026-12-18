using TiBolivia.Prospeccion.Domain;

namespace TiBolivia.Prospeccion.Data;

/// <summary>
/// El Sistema TIBolivia por WhatsApp desde el celular del comercial (pedido de Waldo, 09/12/2026): las campañas por correo
/// siguen andando y esto llega a las empresas que solo publican un celular, que el correo nunca alcanzó (unas 5.000 en la
/// base). No envía nada solo: arma la tarea con el texto listo y el comercial lo revisa y lo manda con el botón WhatsApp,
/// así que no hay plantilla de Meta ni envío masivo. Pocas por día y por rubro, porque cada respuesta la atiende una persona
/// y un número que recibe muchos reportes de spam se pierde.
/// Cómo escribir (docs/campana/PARA_LA_CAMPANA_09-12-2026.md del CRM): el primer mensaje es corto, SIN enlace y con una pregunta;
/// el segundo lleva el enlace (y el video del rubro cuando exista); si dice que no, no se le vuelve a escribir. En lo público solo
/// «GRATIS»: ningún precio. El módulo del rubro viene incluido (gimnasio, tienda, restaurante…), salvo condominios, inmobiliaria, transporte y surtidores,
/// que desde el 14/12/2026 se suman al plan; el de planillas también es aparte y se consulta. Nunca con precio.
/// Las reglas de inscripción están en appsettings.json (Campanas:OtrasAutoInscripciones, destino "Celular").
/// </summary>
public static partial class PaqueteCampanas
{
    public const string PrefijoWhatsAppSistema = "WhatsApp Sistema: ";

    private static async Task SistemaPorWhatsAppAsync(AppDbContext db)
    {
        var sistema = await ServicioAsync(db, "Sistema TIBolivia (CRM): prueba gratis", "");
        const string saludo = "Hola, le escribe {{Comercial}} de TIBolivia, empresa boliviana de sistemas. ";
        const string gratis = "El sistema empieza GRATIS y en el plan gratis el cobro con QR no tiene costo, sin tarjeta y sin instalar nada, con soporte en línea por WhatsApp. " + FrasePromoQrHablada + " ";
        static string registro(string clave) => "Se registra en " + UrlRegistro("whatsapp", clave) + " y si quiere lo configuramos juntos por aquí.";
        const string baja = " Si no le interesa, me avisa y no le vuelvo a escribir.";

        (string Clave, string Para, string Primero, string Segundo)[] segmentos =
        [
            ("Tiendas", "tiendas, minimarkets y almacenes",
                saludo + "¿En {{Empresa}} anotan las ventas en cuaderno o ya usan un sistema? Le pregunto porque tenemos uno gratis para tiendas.",
                gratis + "Cobra con lector de código de barras, calcula el vuelto, avisa qué se está acabando y le muestra la ganancia del día. " +
                "Trae miles de productos ya cargados, y si se corta el internet sigue vendiendo: todo se guarda y se sube solo cuando vuelve. " + registro("Tiendas") + baja),
            ("Restaurantes y panaderías", "restaurantes, panaderías y venta de comida",
                saludo + "¿En {{Empresa}} saben cuánto gastan en insumos contra lo que venden cada día? Tenemos un sistema gratis que lo calcula solo.",
                gratis + "Descuenta los insumos de cada venta según la receta, maneja sabores, tamaños y extras, cierra la caja y cobra con QR que se confirma solo. Si se corta el internet, sigue vendiendo. " +
                registro("Restaurantes y panaderías") + baja),
            ("Gimnasios", "gimnasios y academias",
                saludo + "¿En {{Empresa}} cómo controlan hoy las membresías y quién entra con la mensualidad vencida?",
                "Tenemos un sistema para gimnasios y academias: membresías libres o por sesiones, ingreso por carnet en recepción, renovaciones sin perder días, " +
                "congelar la membresía y aviso de vencimiento por WhatsApp. " + gratis + "Ya trae incluido el módulo de gimnasio. " + registro("Gimnasios") + baja),
            ("Condominios", "administradoras de condominios y edificios",
                saludo + "¿Cuántos edificios o unidades administra {{Empresa}}, y cómo llevan hoy las expensas y la mora?",
                "Tenemos un sistema para administrar condominios: expensas por coeficiente, m² o fijas, cuotas extraordinarias, mora y recibos, " +
                "la cuenta de cada propietario con QR para pagar, informe para la asamblea, portería con autorizados y rondas de guardias con QR. " +
                "El módulo de condominios se suma a su plan. ¿Coordinamos 15 minutos para mostrárselo con uno de sus edificios?" + baja),
            ("Estaciones de servicio", "estaciones de servicio",
                saludo + "¿En {{Empresa}} cómo hacen hoy el arqueo de los turnos de playeros y el parte diario para la ANH?",
                "Tenemos un sistema para la administración de estaciones de servicio: turnos con lectura de totalizadores y arqueo, tanques y varillaje, " +
                "cisternas, venta en playa con placa, flotas a crédito con cupos y vales, y el parte diario para la ANH. Todavía no emite la factura de combustible. " +
                "El módulo de surtidores se suma a su plan. ¿Le muestro cómo funciona en 15 minutos?" + baja),
            ("Seguridad y limpieza", "empresas de seguridad privada y de limpieza",
                saludo + "¿En {{Empresa}} cuántas personas tienen en planilla y con qué hacen hoy los sueldos?",
                "Tenemos planillas de sueldos con aportes, RC-IVA, aguinaldo y finiquito, las novedades de cada empleado y los asientos contables, " +
                "dentro del mismo sistema de ventas y contabilidad. " + gratis + "El módulo de recursos humanos es aparte: se lo explico si le interesa. " + registro("Seguridad y limpieza") + baja),
        ];

        foreach (var s in segmentos)
            await CampanaAsync(db, PrefijoWhatsAppSistema + s.Clave + " (celular)",
                $"Para {s.Para} que solo publican celular. Cada día aparecen en \"Tareas\" unos pocos WhatsApp con el texto listo: " +
                "botón WhatsApp, revisar y enviar desde su celular, mejor de 10 a 11 o de 15 a 17. Primero una pregunta sin enlace; a los 3 días, el enlace.",
                sistema,
                [
                    new(0, await TareaVigenteAsync(db, $"WhatsApp Sistema {s.Clave} 1 (tarea)", "Enviar WhatsApp del Sistema TIB a {{Empresa}}", s.Primero)),
                    new(3, await TareaVigenteAsync(db, $"WhatsApp Sistema {s.Clave} 2 (tarea)", "Enviar WhatsApp de seguimiento del Sistema a {{Empresa}}", s.Segundo)),
                ], activa: true);
    }
}
