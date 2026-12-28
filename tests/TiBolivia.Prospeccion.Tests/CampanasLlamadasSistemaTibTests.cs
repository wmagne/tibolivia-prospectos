using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TiBolivia.Prospeccion.Data;
using TiBolivia.Prospeccion.Domain;

namespace TiBolivia.Prospeccion.Tests;

public class CampanasLlamadasSistemaTibTests
{
    private static async Task<Campana> CampanaAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await PaqueteCampanas.AplicarAsync(db);
        await PaqueteCampanas.AplicarAsync(db);
        return await db.Campanas.Include(c => c.Pasos).ThenInclude(p => p.Plantilla)
            .SingleAsync(c => c.Nombre == PaqueteCampanas.CampanaLlamadasSistemaTib);
    }

    // La coordinadora revisó el guion el 27/12/2026: la factura es un módulo aparte que todavía no emite, y en una llamada no hay
    // asterisco que leer, así que la nota del período gratis tiene que decirse siempre.
    [Fact]
    public async Task El_guion_dice_gratis_con_la_nota_y_no_promete_factura()
    {
        var c = await CampanaAsync();
        Assert.True(c.Activa);
        Assert.Equal(2, c.Pasos.Count);
        Assert.All(c.Pasos, p => Assert.Equal(Canal.Tarea, p.Canal));
        var guion = c.Pasos.OrderBy(p => p.Orden).First().Plantilla.Cuerpo;
        Assert.Contains("TIBolivia se reserva el derecho de definir el tiempo del período gratis.", guion);
        Assert.Contains("ventas, inventario y cobro con QR.", guion);
        Assert.DoesNotContain("y factura", guion);
        Assert.DoesNotContain("Bs", guion);
        Assert.Contains("con permiso para escribirle", guion);
    }

    // Sin esta regla, las empresas de estos rubros con solo teléfono fijo no entraban a ninguna campaña: la general de llamadas
    // las excluye porque las reclaman campañas específicas de correo o celular.
    [Fact]
    public void La_regla_es_de_fijo_especifica_y_deja_afuera_lo_que_no_va_gratis()
    {
        var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")));
        var reglas = json.RootElement.GetProperty("Campanas").GetProperty("OtrasAutoInscripciones").EnumerateArray().ToList();
        var r = reglas.Single(x => x.GetProperty("Campana").GetString() == PaqueteCampanas.CampanaLlamadasSistemaTib);
        Assert.True(r.GetProperty("Habilitada").GetBoolean());
        Assert.Equal("Fijo", r.GetProperty("Destino").GetString());
        var contiene = r.GetProperty("Contiene").GetString()!;
        foreach (var x in new[] { "funerar", "inmobiliar", "licor" }) Assert.DoesNotContain(x, contiene);
        // Una sola persona llama (Waldo, 28/12/2026): entre esta campaña y la general, 30 llamadas por día.
        var general = reglas.Single(x => x.GetProperty("Campana").GetString() == "Llamadas por rubro (teléfono fijo)");
        Assert.Equal(30, r.GetProperty("MaximoPorDia").GetInt32() + general.GetProperty("MaximoPorDia").GetInt32());
    }
}
