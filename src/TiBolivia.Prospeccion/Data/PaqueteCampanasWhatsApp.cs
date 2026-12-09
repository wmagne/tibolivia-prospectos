using TiBolivia.Prospeccion.Domain;

namespace TiBolivia.Prospeccion.Data;

/// <summary>
/// El Sistema TIBolivia por WhatsApp desde el celular del comercial (pedido de Waldo, 09/12/2026): las campañas por correo
/// siguen andando y esto llega a las empresas que solo publican un celular, que el correo nunca alcanzó (unas 5.000 en la
/// base). No envía nada solo: arma la tarea con el texto listo y el comercial lo revisa y lo manda con el botón WhatsApp,
/// así que no hay plantilla de Meta ni envío masivo. Pocas por día y por rubro, porque cada respuesta la atiende una persona
/// y un número que recibe muchos reportes de spam se pierde.
/// Precio: solo el que es verdad para ese rubro. La promoción de US$ 10 es del plan sin módulos; donde hace falta un módulo
/// (gimnasio, condominio, estación, planillas) se dice su precio del catálogo y se ofrece la prueba gratis.
/// Las reglas de inscripción están en appsettings.json (Campanas:OtrasAutoInscripciones, destino "Celular").
/// </summary>
public static partial class PaqueteCampanas
{
    public const string PrefijoWhatsAppSistema = "WhatsApp Sistema: ";

    /// <summary>La frase del precio para los rubros que no necesitan módulo. Cambia sola el 16/12, como el correo.</summary>
    public static string PrecioWhatsAppSistema(DateTime ahoraUtc) =>
        ahoraUtc < FinPromocionSistema
            ? "Pruébelo gratis 15 días; si se registra hasta el 15/12, los 3 primeros meses son US$ 10 al mes y después US$ 20."
            : "Pruébelo gratis 15 días; después son US$ 20 al mes.";

    private static async Task SistemaPorWhatsAppAsync(AppDbContext db)
    {
        var sistema = await ServicioAsync(db, "Sistema TIBolivia (CRM): prueba gratis", "");
        var precio = PrecioWhatsAppSistema(DateTime.UtcNow);
        const string saludo = "Hola, le escribe {{Comercial}} de TIBolivia, empresa cruceña de sistemas. ";
        const string baja = " Si no le interesa, me avisa y no le vuelvo a escribir.";

        (string Clave, string Para, string Primero, string Segundo)[] segmentos =
        [
            ("Tiendas", "tiendas, minimarkets, licorerías y almacenes",
                saludo + "¿En {{Empresa}} la caja cuadra todos los días? Tenemos un sistema que se usa desde el celular o la computadora: " +
                "cobra con código de barras, vende por unidad, six pack o caja, avisa qué se está acabando y cierra la caja por turno. " +
                precio + $" Se registra aquí: {UrlRegistroCrm} ¿Le muestro cómo funciona en 10 minutos?",
                "Le dejo la guía con videos cortos de cómo se vende y se cierra la caja: " + UrlGuiaSistema + " " + precio + baja),
            ("Restaurantes y panaderías", "restaurantes, panaderías y venta de comida",
                saludo + "¿Sabe cuánto gastó hoy en insumos en {{Empresa}} contra lo que vendió? Nuestro sistema descuenta los insumos " +
                "de cada venta según la receta, maneja sabores, tamaños y extras, cierra la caja y cobra con QR confirmado por el banco. " +
                precio + $" Se registra aquí: {UrlRegistroCrm} ¿Le paso un video corto?",
                "Le dejo la guía con videos de cómo funciona: " + UrlGuiaSistema + " Si quiere, lo configuramos juntos con sus productos en una llamada corta." + baja),
            ("Gimnasios", "gimnasios y academias",
                saludo + "Para {{Empresa}}: membresías libres o por sesiones, control de ingreso por carnet en recepción, renovaciones sin perder días, " +
                "congelar la membresía y aviso de vencimiento por WhatsApp. Se prueba gratis 15 días; después es el plan del sistema, US$ 20 al mes, " +
                $"más el módulo de gimnasio, US$ 8,5 al mes. Se registra aquí: {UrlRegistroCrm} ¿Le muestro cómo funciona en 10 minutos?",
                "Retomo mi mensaje sobre el sistema para gimnasios. Si quiere, cargamos juntos sus planes y unos socios de prueba en una llamada corta." + baja),
            ("Condominios", "administradoras de condominios y edificios",
                saludo + "Para administrar condominios: expensas por coeficiente, m² o fijas, cuotas extraordinarias, mora y recibos, " +
                "la cuenta de cada propietario con QR para pagar, informe para la asamblea, portería con autorizados y rondas de guardias con QR. " +
                "¿Cuántos edificios o unidades administra {{Empresa}}? Le preparo una prueba gratis con uno de ellos.",
                "Retomo mi mensaje sobre el sistema para condominios. El plan para administradoras es US$ 90 al mes más el módulo de condominios, " +
                "desde US$ 12,5 al mes con 100 unidades. Se prueba gratis 15 días con uno de sus edificios. ¿Coordinamos 15 minutos?" + baja),
            ("Estaciones de servicio", "estaciones de servicio",
                saludo + "Tenemos un sistema para estaciones de servicio: turnos de playeros con lectura de totalizadores y arqueo, tanques y varillaje, " +
                "cisternas, venta en playa con placa, flotas a crédito con cupos y vales, y el parte diario para la ANH. " +
                "¿Le muestro cómo funciona en 15 minutos con una de las islas de {{Empresa}}?",
                "Retomo mi mensaje sobre el sistema para estaciones de servicio. Es para la administración de la estación (no emite todavía la factura de combustible). " +
                "El módulo cuesta US$ 25 al mes hasta 8 mangueras, más el plan del sistema, y se prueba gratis 15 días. ¿Coordinamos una demostración?" + baja),
            ("Seguridad y limpieza", "empresas de seguridad privada y de limpieza",
                saludo + "Para empresas con mucho personal como {{Empresa}}: planillas de sueldos con aportes, RC-IVA, aguinaldo y finiquito, " +
                "las novedades de cada empleado y los asientos contables, todo en el mismo sistema de ventas y contabilidad. " +
                "¿Cuántas personas tienen en planilla? Le preparo una prueba gratis de 15 días.",
                "Retomo mi mensaje sobre las planillas. El módulo de Recursos Humanos cuesta US$ 10 al mes con 10 empleados y US$ 0,65 por cada empleado más, " +
                "sobre el plan del sistema. ¿Le muestro en 15 minutos cómo sale una planilla?" + baja),
        ];

        foreach (var s in segmentos)
            await CampanaAsync(db, PrefijoWhatsAppSistema + s.Clave + " (celular)",
                $"Para {s.Para} que solo publican celular. Cada día aparecen en \"Tareas\" unos pocos WhatsApp con el texto listo: " +
                "botón WhatsApp, revisar y enviar desde su celular. Seguimiento a los 3 días.",
                sistema,
                [
                    new(0, await TareaVigenteAsync(db, $"WhatsApp Sistema {s.Clave} 1 (tarea)", "Enviar WhatsApp del Sistema TIBolivia a {{Empresa}}", s.Primero)),
                    new(3, await TareaVigenteAsync(db, $"WhatsApp Sistema {s.Clave} 2 (tarea)", "Enviar WhatsApp de seguimiento del Sistema a {{Empresa}}", s.Segundo)),
                ], activa: true);
    }
}
