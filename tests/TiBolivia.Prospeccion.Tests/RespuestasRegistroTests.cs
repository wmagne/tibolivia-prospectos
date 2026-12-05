using TiBolivia.Prospeccion.Domain;
using TiBolivia.Prospeccion.Services;

namespace TiBolivia.Prospeccion.Tests;

public class RespuestasRegistroTests
{
    private static Prospecto ConCampana(out InscripcionCampana inscripcion)
    {
        var p = new Prospecto { Empresa = "Importadora Ejemplo SRL", Estado = EstadoProspecto.Contactado };
        inscripcion = new InscripcionCampana { Campana = new Campana { Nombre = "Prueba", PausarAlResponder = true },
            Prospecto = p, Estado = EstadoInscripcion.Activa, ProximoEnvio = new DateTime(2026, 12, 6) };
        p.Inscripciones.Add(inscripcion);
        return p;
    }

    [Fact]
    public void Una_respuesta_normal_lo_deja_como_interesado_y_pausa_la_campana()
    {
        var p = ConCampana(out var i);
        Respuestas.Registrar(p, new DateTime(2026, 12, 5));
        Assert.Equal(EstadoProspecto.Interesado, p.Estado);
        Assert.Equal(EstadoInscripcion.Pausada, i.Estado);
    }

    [Fact]
    public void Si_no_le_interesa_no_queda_como_interesado_y_no_se_le_escribe_mas()
    {
        var p = ConCampana(out var i);
        var noInteresa = RespuestaAutomatica.Clasificar("No me interesa, gracias", null) == IntencionRespuesta.NoInteresa;
        Respuestas.Registrar(p, new DateTime(2026, 12, 5), noInteresa);
        Assert.Equal(EstadoProspecto.Perdido, p.Estado);
        Assert.Equal(EstadoInscripcion.Detenida, i.Estado);
        Assert.Null(i.ProximoEnvio);
    }
}
