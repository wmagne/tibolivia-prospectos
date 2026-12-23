using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TiBolivia.Prospeccion.Data;
using TiBolivia.Prospeccion.Domain;
using TiBolivia.Prospeccion.Services;

namespace TiBolivia.Prospeccion.Tests;

public class RespuestaAutomaticaTests
{
    [Theory]
    [InlineData("Me interesa, ¿cuándo podemos ver una demo?", null, IntencionRespuesta.PideDemo)]
    [InlineData("Buenas, quisiera saber el precio", null, IntencionRespuesta.PideDemo)]
    [InlineData("", "Diagnóstico gratuito - Importadora X", IntencionRespuesta.PideDemo)]
    [InlineData("¿Funciona con varias sucursales?", null, IntencionRespuesta.Pregunta)]
    [InlineData("No me interesa, gracias", null, IntencionRespuesta.NoInteresa)]
    [InlineData("Por favor darme de baja", null, IntencionRespuesta.NoInteresa)]
    [InlineData("Recibido.", null, IntencionRespuesta.Otro)]
    public void Clasifica_lo_que_escribio_la_empresa(string texto, string? asunto, IntencionRespuesta esperada) =>
        Assert.Equal(esperada, RespuestaAutomatica.Clasificar(texto, asunto));

    [Fact]
    public void No_cuenta_lo_que_dice_nuestro_correo_citado_debajo()
    {
        var texto = "Recibido.\nEl lun, 9 nov 2026 a las 10:00, TI Bolivia escribió:\n> ¿Le mostramos una demo? Precio desde Bs 79";
        Assert.Equal(IntencionRespuesta.Otro, RespuestaAutomatica.Clasificar(texto, "Re: su app"));
    }

    [Fact]
    public void Los_parametros_para_Meta_no_llevan_saltos_de_linea()
    {
        Assert.Equal("Hola mundo así", AvisoInteresado.Limpio("Hola\n\tmundo     así "));
        Assert.Equal("-", AvisoInteresado.Limpio("  "));
    }

    [Fact]
    public void La_plantilla_del_aviso_no_empieza_ni_termina_con_variable()
    {
        var t = AvisoInteresado.TextoPlantillaAviso.Trim().TrimEnd('.', ' ');
        Assert.False(t.StartsWith("{{"));
        Assert.False(t.EndsWith("}}"));
        Assert.Equal(5, AvisoInteresado.EjemplosPlantillaAviso.Length);
    }

    private sealed class CorreoFalso : IEnviadorEmail
    {
        public List<CorreoSaliente> Enviados { get; } = [];
        public Task<ResultadoEnvio> EnviarAsync(CorreoSaliente c, CancellationToken ct) { Enviados.Add(c); return Task.FromResult(ResultadoEnvio.Ok("id")); }
    }

    private sealed class Monitor<T>(T v) : IOptionsMonitor<T>, IOptionsSnapshot<T> where T : class
    {
        public T CurrentValue => v; public T Value => v;
        public T Get(string? name) => v;
        public IDisposable? OnChange(Action<T, string?> l) => null;
    }

    private static async Task<(AppDbContext Db, CorreoFalso Correo, RespuestaAutomatica R, Prospecto P)> CrearAsync(string? email = "ventas@empresa.com.bo")
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var p = new Prospecto { Empresa = "Empresa SRL", Email = email, Telefono = "59133334444" };
        db.Prospectos.Add(p);
        await db.SaveChangesAsync();
        var whatsapp = new Monitor<WhatsAppOptions>(new WhatsAppOptions { NumeroComercial = "59170000000" });
        var render = new RenderizadorPlantillas(Options.Create(new CampanasOptions()), Options.Create(new SmtpOptions()), whatsapp);
        var correo = new CorreoFalso();
        return (db, correo, new RespuestaAutomatica(db, correo, render, whatsapp, TimeProvider.System, NullLogger<RespuestaAutomatica>.Instance), p);
    }

    [Fact]
    public async Task Responde_una_vez_y_no_se_cruza_con_un_contestador()
    {
        var (db, correo, r, p) = await CrearAsync();
        Assert.True(await r.ResponderAsync(p, "Su app de pedidos", "Me interesa una demo", default));
        Assert.False(await r.ResponderAsync(p, "Re: Su app de pedidos", "Gracias por escribirnos", default));
        var c = Assert.Single(correo.Enviados);
        Assert.Equal("Re: Su app de pedidos", c.Asunto);
        Assert.Contains("wa.me/59170000000", c.Html);
        Assert.Single(await db.Mensajes.Where(m => m.Direccion == DireccionMensaje.Saliente).ToListAsync());
    }

    [Fact]
    public async Task No_responde_a_quien_no_le_interesa_ni_sin_correo()
    {
        var (_, correo, r, p) = await CrearAsync();
        Assert.False(await r.ResponderAsync(p, "x", "No nos interesa, gracias", default));
        p.BajaEmail = true;
        Assert.False(await r.ResponderAsync(p, "x", "Me interesa", default));
        Assert.Empty(correo.Enviados);
    }
}

public class ContestadoresTests
{
    [Theory]
    [InlineData("¡Gracias por escribirnos! En ASISCO ofrecemos asistencia administrativa. Un miembro de nuestro equipo revisará tu mensaje y responderá a la brevedad; consulte costos en la web.")]
    [InlineData("Gracias por tu mensaje, te responderemos lo antes posible.")]
    [InlineData("Le agradecemos por ponerse en contacto con nosotros. Esta es una respuesta automática.")]
    public void Un_contestador_automatico_no_es_un_pedido_de_demo(string texto) =>
        Assert.Equal(IntencionRespuesta.Otro, RespuestaAutomatica.Clasificar(texto, "Re: propuesta"));

    [Fact]
    public void Pedir_informacion_por_WhatsApp_si_es_un_pedido() =>
        Assert.Equal(IntencionRespuesta.PideDemo, RespuestaAutomatica.Clasificar("Me podria dar mas información al numero de WhatsApp 63597071", "Diagnóstico gratuito - Importadora"));
}

public class SaludosWhatsAppTests
{
    [Theory]
    [InlineData("Gracias por comunicarte con Met Hotel La Paz. ¿Cómo podemos ayudarte?")]
    [InlineData("Bienvenid@ a Electrodomésticos Luana, ¿con quien tengo el gusto? Le hacemos cotizaciones y asesoramiento gratuito.")]
    [InlineData("Hola como esta Empresa Jhimbo Encuentranos en Santa Cruz En seguida lo Atendemos")]
    [InlineData("Gracias por comunicarte con Pintura Caracol. Por favor dejanos los siguientes datos para derivar su solicitud")]
    public void El_saludo_automatico_de_WhatsApp_Business_no_es_interes(string texto)
    {
        Assert.True(RespuestaAutomatica.EsContestador(texto));
        Assert.Equal(IntencionRespuesta.Otro, RespuestaAutomatica.Clasificar(texto, null));
    }

    [Fact]
    public void Podemos_no_es_pedir_una_demo() =>
        Assert.NotEqual(IntencionRespuesta.PideDemo, RespuestaAutomatica.Clasificar("Sí, podemos hablar el lunes", null));

    [Fact]
    public void Una_persona_que_pide_precio_si_cuenta() =>
        Assert.Equal(IntencionRespuesta.PideDemo, RespuestaAutomatica.Clasificar("Hola, ¿qué precio tiene el sistema para hoteles?", null));
}

public class MasSaludosTests
{
    [Theory]
    [InlineData("Gracias por su preferencia! Por favor indíquenos cual de nuestros hoteles le gustaría reservar")]
    [InlineData("Hola! Cornerstone Café Bistró te saluda, estamos para servirte! Nuestros horarios de atención son de Lunes a Domingos")]
    public void Otros_saludos_de_negocio(string texto) => Assert.True(RespuestaAutomatica.EsContestador(texto));

    [Theory]
    [InlineData("*Continue setting up your account* You have a few steps left to get started. Need help?")]
    [InlineData("Please verify your email address to finish signing up.")]
    public void Los_avisos_de_plataformas_no_son_interesados(string texto)
    {
        Assert.True(RespuestaAutomatica.EsContestador(texto));
        Assert.Equal(IntencionRespuesta.Otro, RespuestaAutomatica.Clasificar(texto, null));
    }

    [Theory]
    [InlineData("Tienen alguna empresa con la que trabajan...?")]
    [InlineData("Hola! 😊")]
    public void Una_persona_no_es_contestador(string texto) => Assert.False(RespuestaAutomatica.EsContestador(texto));
}
