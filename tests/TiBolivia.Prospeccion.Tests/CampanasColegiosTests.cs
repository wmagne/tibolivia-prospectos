using Microsoft.EntityFrameworkCore;
using TiBolivia.Prospeccion.Data;

namespace TiBolivia.Prospeccion.Tests;

public class CampanasColegiosTests
{
    // Revisado con la coordinadora el 01/01/2027: el Facturador no emite la factura del sector educativo, el «piloto de 2 meses»
    // ponía plazo al período gratis, y el recargo por mora nace apagado. Ninguna de esas promesas puede volver a salir.
    private static readonly string[] YaNoSeDice = ["factura", "Factura", "piloto", "2 meses", "recargo", "mora"];

    private static AppDbContext Base() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static string SinNotaDeFactura(string texto) => texto.Replace("Si preguntan por factura: «consúltenos», sin prometerla.", "");

    [Fact]
    public async Task Los_textos_de_colegios_no_prometen_factura_ni_plazos_y_dicen_GRATIS()
    {
        var db = Base();
        await PaqueteCampanas.AplicarAsync(db);
        var plantillas = await db.Plantillas.Where(p => p.Nombre.StartsWith("Colegios ")).ToListAsync();
        Assert.Equal(4, plantillas.Count);
        foreach (var p in plantillas)
            foreach (var x in YaNoSeDice)
                Assert.DoesNotContain(x, SinNotaDeFactura(p.Asunto + " " + p.Cuerpo));
        foreach (var p in plantillas.Where(p => !p.Nombre.StartsWith("Colegios 4")))
        {
            Assert.Contains("GRATIS*", p.Cuerpo);
            Assert.Contains("*TIBolivia se reserva el derecho de definir el tiempo del período gratis.", p.Cuerpo);
        }
        Assert.All(plantillas.Where(p => p.Canal == Domain.Canal.Email), p => Assert.Contains("{{BotonesContacto}}", p.Cuerpo));
        var servicio = await db.Servicios.SingleAsync(s => s.Nombre == "Cobro de pensiones con QR para colegios");
        foreach (var x in YaNoSeDice) Assert.DoesNotContain(x, servicio.Descripcion);
    }

    // En el servidor las plantillas ya existen con el texto viejo: el nuevo lo reemplaza sin crear otra campaña.
    [Fact]
    public async Task El_texto_nuevo_reemplaza_al_guardado_sin_duplicar_la_campana()
    {
        var db = Base();
        db.Servicios.Add(new Domain.Servicio { Nombre = "Cobro de pensiones con QR para colegios", Descripcion = "factura electrónica" });
        db.Plantillas.Add(new Domain.Plantilla { Nombre = "Colegios 1 · Presentación", Canal = Domain.Canal.Email, Asunto = "factura automática", Cuerpo = "piloto de 2 meses sin costo" });
        db.Plantillas.Add(new Domain.Plantilla { Nombre = "Colegios 4 · Llamada (tarea)", Canal = Domain.Canal.Tarea, Asunto = "viejo", Cuerpo = "con 2 meses de prueba sin costo" });
        await db.SaveChangesAsync();
        await PaqueteCampanas.AplicarAsync(db);
        await PaqueteCampanas.AplicarAsync(db);
        Assert.Equal(1, await db.Campanas.CountAsync(c => c.Nombre == "Colegios: cobro de pensiones con QR y factura automática"));
        Assert.Equal(4, await db.Plantillas.CountAsync(p => p.Nombre.StartsWith("Colegios ")));
        var p1 = await db.Plantillas.SingleAsync(p => p.Nombre == "Colegios 1 · Presentación");
        Assert.DoesNotContain("factura", p1.Asunto + p1.Cuerpo);
        Assert.DoesNotContain("2 meses", (await db.Plantillas.SingleAsync(p => p.Nombre == "Colegios 4 · Llamada (tarea)")).Cuerpo);
        Assert.DoesNotContain("factura", (await db.Servicios.SingleAsync(s => s.Nombre == "Cobro de pensiones con QR para colegios")).Descripcion);
    }
}
