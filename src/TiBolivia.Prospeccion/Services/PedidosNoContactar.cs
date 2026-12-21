namespace TiBolivia.Prospeccion.Services;

/// <summary>
/// Empresas que pidieron no recibir más mensajes, o que dijeron que no les interesa, y que el responsable mandó marcar.
/// Va en el código y no en un formulario porque cada baja queda así anotada con su fecha y su motivo en la historia del
/// repositorio, y el servidor la aplica con «no-contactar» (primero en ensayo).
/// </summary>
public static class PedidosNoContactar
{
    public sealed record Pedido(string Empresa, string Motivo);

    public static readonly IReadOnlyList<Pedido> Lista =
    [
        new("Blue - Pastelería Artesanal", "Contestó el 03/12/2026 que por ahora no le interesa (orden de Waldo, 21/12/2026)"),
        new("Veterinaria Lassie", "Pidió no recibir más mensajes (orden de Waldo, 21/12/2026)"),
    ];

    /// <summary>El nombre se compara sin mayúsculas ni espacios de más, para que una carga con otra capitalización no se escape.</summary>
    public static Pedido? Buscar(string? empresa)
    {
        var clave = Normalizar(empresa);
        return clave.Length == 0 ? null : Lista.FirstOrDefault(p => Normalizar(p.Empresa) == clave);
    }

    static string Normalizar(string? s) =>
        string.Join(' ', (s ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
}
