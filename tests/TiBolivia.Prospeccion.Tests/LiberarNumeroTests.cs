using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TiBolivia.Prospeccion.Services;

namespace TiBolivia.Prospeccion.Tests;

/// <summary>El candado de «liberar número»: nunca se suelta un número distinto del que se pidió.</summary>
public class LiberarNumeroTests
{
    private sealed class SinRed : HttpMessageHandler
    {
        public int Pedidos;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            Pedidos++;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent("{\"success\":true}") });
        }
    }

    [Theory]
    [InlineData("70935349")]
    [InlineData("4609998")]
    [InlineData("")]
    public async Task Si_el_numero_no_coincide_no_se_llama_a_Meta(string pedido)
    {
        var red = new SinRed();
        var c = CrearConfigurador(red);
        await Assert.ThrowsAsync<InvalidOperationException>(() => c.LiberarNumeroAsync(pedido, "+591 64609998", default));
        Assert.Equal(0, red.Pedidos);
    }

    [Fact]
    public async Task Si_coincide_se_pide_a_Meta_una_sola_vez()
    {
        var red = new SinRed();
        await CrearConfigurador(red).LiberarNumeroAsync("64609998", "+591 64609998", default);
        Assert.Equal(1, red.Pedidos);
    }

    private static ConfiguradorMeta CrearConfigurador(HttpMessageHandler red) =>
        (ConfiguradorMeta)Activator.CreateInstance(typeof(ConfiguradorMeta), CrearArgumentos(red))!;

    private static object[] CrearArgumentos(HttpMessageHandler red)
    {
        var ctor = typeof(ConfiguradorMeta).GetConstructors().Single();
        return ctor.GetParameters().Select(p => p.ParameterType switch
        {
            var t when t == typeof(HttpClient) => (object)new HttpClient(red),
            var t when t.IsGenericType && t.GetGenericArguments()[0] == typeof(WhatsAppOptions) =>
                new Opciones<WhatsAppOptions>(new WhatsAppOptions { PhoneNumberId = "100000000000001", AccessToken = "token-de-prueba" }),
            var t when t.Name.StartsWith("ILogger") => Activator.CreateInstance(typeof(NullLogger<>).MakeGenericType(t.GetGenericArguments()[0]))!,
            _ => throw new InvalidOperationException($"Falta simular {p.ParameterType.Name}"),
        }).ToArray();
    }

    private sealed class Opciones<T>(T v) : IOptionsSnapshot<T>, IOptionsMonitor<T>, IOptions<T> where T : class
    {
        public T Value => v; public T CurrentValue => v;
        public T Get(string? name) => v;
        public IDisposable? OnChange(Action<T, string?> l) => null;
    }
}
