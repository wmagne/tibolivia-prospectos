using TiBolivia.Prospeccion.Domain;

namespace TiBolivia.Prospeccion.Services;

public static class Respuestas
{
    /// <summary>
    /// El prospecto respondió (correo o WhatsApp): se pausan sus secuencias para que lo atienda una persona
    /// y pasa a "Interesado". Requiere Inscripciones y su Campana cargadas.
    /// </summary>
    /// <param name="noInteresa">Si contestó que no le interesa: no es un interesado. Se detienen todas sus secuencias
    /// (seguir escribiéndole después de un «no» quema la marca) y queda como perdido, que las campañas ya no tocan.</param>
    public static void Registrar(Prospecto p, DateTime cuando, bool noInteresa = false)
    {
        p.UltimaRespuestaEn = cuando;
        p.ActualizadoEn = DateTime.UtcNow;
        foreach (var i in p.Inscripciones.Where(i => i.Estado == EstadoInscripcion.Activa && i.Campana.PausarAlResponder))
        {
            i.Estado = EstadoInscripcion.Pausada;
            i.ProximoEnvio = null;
        }
        if (noInteresa)
        {
            foreach (var i in p.Inscripciones.Where(i => i.Estado is EstadoInscripcion.Activa or EstadoInscripcion.Pausada))
            {
                i.Estado = EstadoInscripcion.Detenida;
                i.ProximoEnvio = null;
            }
            if (p.Estado is EstadoProspecto.Nuevo or EstadoProspecto.Contactado or EstadoProspecto.Interesado)
                p.Estado = EstadoProspecto.Perdido;
            return;
        }
        if (p.Estado is EstadoProspecto.Nuevo or EstadoProspecto.Contactado)
            p.Estado = EstadoProspecto.Interesado;
    }
}
