namespace TiBolivia.Prospeccion.Services;

public class SmtpOptions
{
    public string? Host { get; set; }
    /// <summary>465 = SSL/TLS directo (recomendado). 587 = STARTTLS (solo si la red bloquea el 465).</summary>
    public int Port { get; set; } = 465;
    /// <summary>true solo con el puerto 587.</summary>
    public bool UsarStartTls { get; set; }
    public string? Usuario { get; set; }
    public string? Password { get; set; }
    public string RemitenteNombre { get; set; } = "TI Bolivia";
    public string RemitenteEmail { get; set; } = "comercial@tibolivia.com";
    /// <summary>
    /// false (recomendado): las respuestas llegan a la casilla del remitente, que el sistema revisa por IMAP.
    /// true: las respuestas van directo al correo del comercial asignado (el sistema no las detecta).
    /// </summary>
    public bool ResponderAlComercial { get; set; }
    /// <summary>Sin servidor o sin contraseña los correos solo se registran (modo simulación).</summary>
    public bool Simulacion => string.IsNullOrWhiteSpace(Host) || (!string.IsNullOrWhiteSpace(Usuario) && string.IsNullOrWhiteSpace(Password));
}

/// <summary>Lectura de la casilla del remitente para detectar respuestas de los prospectos.</summary>
public class ImapOptions
{
    public bool Habilitado { get; set; } = true;
    public string? Host { get; set; }
    public int Port { get; set; } = 993;
    /// <summary>Si están vacíos se usan el usuario y la contraseña de Smtp.</summary>
    public string? Usuario { get; set; }
    public string? Password { get; set; }
    public string Carpeta { get; set; } = "INBOX";
    public int IntervaloSegundos { get; set; } = 120;
    /// <summary>Cuántos días hacia atrás revisar en cada lectura (los ya registrados se omiten).</summary>
    public int DiasARevisar { get; set; } = 3;
}

public static class ProveedoresWhatsApp
{
    /// <summary>API oficial de Meta (WhatsApp Business Cloud API). Recomendado para prospectos.</summary>
    public const string Meta = "Meta";
    /// <summary>TextMeBot: servicio no oficial que usa un WhatsApp normal vinculado por QR.</summary>
    public const string TextMeBot = "TextMeBot";
}

public class TextMeBotOptions
{
    public string? ApiKey { get; set; }
    public string Url { get; set; } = "https://api.textmebot.com/send.php";
    /// <summary>Pausa entre mensajes para no ser bloqueado por WhatsApp (TextMeBot recomienda varios segundos).</summary>
    public int SegundosEntreMensajes { get; set; } = 8;
    /// <summary>Clave que debe ir en la URL del webhook (?token=...) para aceptar mensajes entrantes.</summary>
    public string? TokenWebhook { get; set; }
}

public class WhatsAppOptions
{
    /// <summary>"Meta" (por defecto) o "TextMeBot".</summary>
    public string Proveedor { get; set; } = ProveedoresWhatsApp.Meta;

    /// <summary>
    /// true cuando la bandeja de WhatsApp del CRM está suscrita al mismo número: los mensajes de números que no están
    /// en la base y los que vienen de un anuncio los atiende el CRM. Aquí solo se registran, sin contestar ni avisar,
    /// para que el cliente no reciba dos saludos ni el comercial dos avisos por la misma persona.
    /// </summary>
    public bool NuevosYAnunciosLosAtiendeElCrm { get; set; }

    /// <summary>
    /// false: las campañas no mandan ningún WhatsApp por la API de Meta (cada mensaje entregado se cobra). Los pasos se
    /// saltan con el motivo anotado. No afecta los avisos al comercial, SICOES ni las respuestas a quien escribe.
    /// Pausado por gerencia el 04/12/2026, después del cobro de los envíos del 01/12.
    /// </summary>
    public bool CampanasPorApi { get; set; } = true;

    /// <summary>
    /// false: el sistema no usa la API de WhatsApp de Meta para nada (no se envía ni se cobra). Los avisos al comercial y
    /// los de SICOES salen por correo. Decisión de gerencia del 04/12/2026: trabajar solo por correo.
    /// </summary>
    public bool UsarApiMeta { get; set; } = true;
    public TextMeBotOptions TextMeBot { get; set; } = new();
    public bool EsMeta => !string.Equals(Proveedor, ProveedoresWhatsApp.TextMeBot, StringComparison.OrdinalIgnoreCase);

    public string ApiVersion { get; set; } = "v23.0";
    /// <summary>Dirección de la API de Meta (solo se cambia para pruebas).</summary>
    public string GraphUrl { get; set; } = "https://graph.facebook.com";
    /// <summary>Identificador del número en Meta (no es el número de teléfono).</summary>
    public string? PhoneNumberId { get; set; }
    /// <summary>Identificador de la cuenta de WhatsApp Business (WABA); permite consultar las plantillas.</summary>
    public string? BusinessAccountId { get; set; }
    /// <summary>Identificador de la app en developers.facebook.com (solo para conectar el webhook automáticamente).</summary>
    public string? AppId { get; set; }
    public string? AccessToken { get; set; }
    /// <summary>Token que se configura en Meta para verificar el webhook.</summary>
    public string? VerifyToken { get; set; }
    /// <summary>App Secret de Meta: valida la firma X-Hub-Signature-256 de los webhooks.</summary>
    public string? AppSecret { get; set; }
    /// <summary>Política de Meta: solo escribir a quien dio su consentimiento (opt-in).</summary>
    public bool RequerirConsentimiento { get; set; } = true;
    /// <summary>Campañas autorizadas por el dueño para escribir con plantilla de marketing aprobada a quien no dio su permiso
    /// (primer contacto). La plantilla trae el botón "Ahora no", que da de baja al prospecto para cuidar la calidad del número.</summary>
    public List<string> CampanasSinConsentimiento { get; set; } = [];
    /// <summary>Número de WhatsApp de la empresa (con código de país) al que llevan los botones de los correos.
    /// Quien escribe ahí da su permiso (opt-in) y entra a la conversación del sistema.</summary>
    public string? NumeroPublico { get; set; }
    /// <summary>Celular del comercial (WhatsApp de la app del teléfono). Va junto al oficial en los correos, porque los mensajes
    /// al número oficial entran al sistema (menú Mensajes y aviso por correo), no a un celular.</summary>
    public string? NumeroComercial { get; set; }
    /// <summary>Mensaje automático para quien escribe por primera vez (o tras 24 h sin conversación) si no hay chatbot.</summary>
    public string? MensajeBienvenida { get; set; }
    public bool Simulacion => EsMeta
        ? string.IsNullOrWhiteSpace(AccessToken) || string.IsNullOrWhiteSpace(PhoneNumberId)
        : string.IsNullOrWhiteSpace(TextMeBot.ApiKey);
    public string Url(string ruta) => $"{GraphUrl.TrimEnd('/')}/{ApiVersion}/{ruta}";
}

public class ChatbotOptions
{
    /// <summary>URL del chatbot de la página de TI Bolivia que recibe los mensajes entrantes de WhatsApp.</summary>
    public string? Url { get; set; }
    public string? ApiKey { get; set; }
    public int TimeoutSegundos { get; set; } = 20;
}

public class CampanasOptions
{
    public int IntervaloSegundos { get; set; } = 60;
    public int LoteMaximo { get; set; } = 50;
    public string ZonaHoraria { get; set; } = "America/La_Paz";
    public int HoraInicio { get; set; } = 8;
    public int HoraFin { get; set; } = 18;
    public bool EnviarFinDeSemana { get; set; }
    public int MaxIntentos { get; set; } = 3;
    /// <summary>URL pública del sistema (para enlaces de baja en los correos).</summary>
    public string UrlPublica { get; set; } = "https://localhost:7058";
    public AutoInscripcionOptions AutoInscripcion { get; set; } = new();
    /// <summary>Feriados (AAAA-MM-DD) en los que no se envía nada.</summary>
    public List<string> Feriados { get; set; } = [];
    /// <summary>Reglas adicionales, p. ej. campañas de WhatsApp o llamadas para prospectos sin correo.</summary>
    public List<AutoInscripcionOptions> OtrasAutoInscripciones { get; set; } = [];
}

/// <summary>Inscripción gradual de los prospectos nuevos con correo en una campaña (ver InscripcionAutomatica).</summary>
public class AutoInscripcionOptions
{
    public bool Habilitada { get; set; }
    public string Campana { get; set; } = "Publicidad por rubro (correo)";
    public int MaximoPorDia { get; set; } = 200;
    /// <summary>A quién inscribe: "Correo" (con correo válido), "Celular" (sin correo, con celular), "Fijo" (sin correo, solo teléfono fijo)
    /// "Cualquiera" (prospecto nuevo con correo o teléfono; la campaña mezcla canales) o "Recontactar" (con correo, ya recibió
    /// campañas hace más de DiasDesdeUltimaCampana días, nunca respondió y no está en ninguna en curso).</summary>
    public string Destino { get; set; } = "Correo";
    /// <summary>Opcional: solo prospectos cuyo rubro empieza con este texto (p. ej. "Salud").</summary>
    public string? Rubro { get; set; }
    /// <summary>Opcional: solo prospectos cuyo origen empieza con este texto (p. ej. "Lista: 07-plan").</summary>
    public string? Origen { get; set; }
    /// <summary>Opcional: palabras separadas por "|"; el prospecto entra si su nombre, necesidad o notas contienen alguna
    /// (p. ej. "hotel|hostal|residencial").</summary>
    public string? Contiene { get; set; }
    /// <summary>Opcional: solo prospectos con sitio web propio (p. ej. para ofrecer el asistente con IA para la web).</summary>
    public bool ConSitioWeb { get; set; }
    /// <summary>Para Destino "Recontactar": días desde que entró a su última campaña sin responder.</summary>
    public int DiasDesdeUltimaCampana { get; set; } = 30;
    public bool EsEspecifica => !string.IsNullOrWhiteSpace(Rubro) || !string.IsNullOrWhiteSpace(Origen) || !string.IsNullOrWhiteSpace(Contiene) || ConSitioWeb;
}

public record ResultadoEnvio(bool Exito, string? ProveedorId, string? Error)
{
    public static ResultadoEnvio Ok(string? id) => new(true, id, null);
    public static ResultadoEnvio Falla(string error) => new(false, null, error);
}

/// <summary>Reporte diario de actividades por correo (ver ReporteDiario).</summary>
public class ReportesOptions
{
    public bool Habilitado { get; set; }
    public string? Para { get; set; }
    /// <summary>Copia; varias direcciones separadas por coma.</summary>
    public string? Copia { get; set; }
    /// <summary>Hora local (Bolivia) a partir de la cual se envía el reporte del día.</summary>
    public int HoraEnvio { get; set; } = 18;
    public int MinutoEnvio { get; set; } = 30;
}
