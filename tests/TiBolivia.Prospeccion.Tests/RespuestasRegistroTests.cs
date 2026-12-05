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

    // Textos reales que el informe del 04/12/2026 mostraba como «interesados».
    [Theory]
    [InlineData("No pude identificar su mensaje anterior. Si necesita información sobre algún inmueble, cuénteme cómo puedo ayudarle!")]
    [InlineData("¡Hola! Bienvenido a Zedani ✨ Para guiarle mejor: ¿desde qué ciudad de Bolivia nos escribe?")]
    [InlineData("Con gusto le cotizamos su flete. Envíe su solicitud a comercial@ejemplo.com, para que quede registrada.")]
    [InlineData("Gracias por comunicarte con Met Hotel La Paz. ¿Cómo podemos ayudarte?")]
    public void Los_bots_de_WhatsApp_no_son_interesados(string texto) =>
        Assert.True(RespuestaAutomatica.EsContestador(texto));

    [Theory]
    [InlineData("Ahora no", IntencionRespuesta.NoInteresa)]
    [InlineData("Ahora no.", IntencionRespuesta.NoInteresa)]
    [InlineData("Hola, buenas tardes. Por ahora no estamos interesados en el servicio.", IntencionRespuesta.NoInteresa)]
    [InlineData("Sí, me interesa", IntencionRespuesta.PideDemo)]
    [InlineData("Ahora no puedo, llámeme el lunes", IntencionRespuesta.PideDemo)]
    public void El_boton_ahora_no_es_un_no(string texto, IntencionRespuesta esperada) =>
        Assert.Equal(esperada, RespuestaAutomatica.Clasificar(texto, null));
}
