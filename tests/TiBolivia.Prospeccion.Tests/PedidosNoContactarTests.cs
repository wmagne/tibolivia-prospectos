using TiBolivia.Prospeccion.Services;
using Xunit;

namespace TiBolivia.Prospeccion.Tests;

public class PedidosNoContactarTests
{
    [Theory]
    [InlineData("Blue - Pastelería Artesanal")]
    [InlineData("veterinaria  LASSIE ")]
    public void Encuentra_a_las_empresas_que_pidieron_la_baja(string empresa) =>
        Assert.NotNull(PedidosNoContactar.Buscar(empresa));

    [Theory]
    [InlineData("Veterinaria Lassie Norte")]
    [InlineData("Blue")]
    [InlineData("")]
    [InlineData(null)]
    public void No_marca_a_otra_empresa_por_un_nombre_parecido(string? empresa) =>
        Assert.Null(PedidosNoContactar.Buscar(empresa));
}
