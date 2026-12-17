using Microsoft.EntityFrameworkCore;
using TiBolivia.Prospeccion.Data;

namespace TiBolivia.Prospeccion.Tests;

public class CampanasFacturadorTests
{
    // Decisión de Waldo del 16/12 (opción A): la mensualidad del Facturador incluye solo el alta ante Impuestos. La instalación
    // (carga de productos, códigos del SIN, configuración y capacitación) es un pago único aparte. Un correo que diga
    // «capacitación incluida» promete algo que se cobra.
    [Fact]
    public async Task Las_campanas_del_Facturador_no_prometen_la_capacitacion_incluida_y_dicen_que_la_instalacion_va_aparte()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await PaqueteCampanas.AplicarAsync(db);
        var campanas = await db.Campanas.Include(c => c.Pasos).ThenInclude(p => p.Plantilla)
            .Where(c => c.Nombre == "Facturación SIAT desde Bs 79 (sitio web)" || c.Nombre.StartsWith("Novedades TIBolivia")).ToListAsync();
        Assert.Equal(2, campanas.Count);
        foreach (var p in campanas.SelectMany(c => c.Pasos))
        {
            var texto = p.Plantilla.Asunto + " " + p.Plantilla.Cuerpo;
            Assert.DoesNotContain("capacitación están incluidas", texto, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("capacitación incluida", texto, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("con el alta incluida", texto, StringComparison.OrdinalIgnoreCase);
        }
        var correo1 = campanas.SelectMany(c => c.Pasos).Single(p => p.Plantilla.Nombre == "Facturación web 1 · Planes desde Bs 79").Plantilla.Cuerpo;
        Assert.Contains("alta ante Impuestos", correo1);
        Assert.Contains("pago único aparte", correo1);
    }

    // Las plantillas del Facturador ya existen en el servidor: si se crean con CorreoAsync y no con la versión «Vigente», el
    // texto nuevo nunca reemplaza al viejo y se sigue mandando la promesa anterior.
    [Fact]
    public async Task El_texto_nuevo_reemplaza_al_que_ya_estaba_guardado()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Plantillas.Add(new Domain.Plantilla { Nombre = "Facturación web 1 · Planes desde Bs 79", Canal = Domain.Canal.Email, Asunto = "viejo", Cuerpo = "El alta, las pruebas piloto y la capacitación están incluidas." });
        db.Plantillas.Add(new Domain.Plantilla { Nombre = "Facturación web 2 · WhatsApp (tarea)", Canal = Domain.Canal.Tarea, Asunto = "viejo", Cuerpo = "con el alta incluida" });
        await db.SaveChangesAsync();
        await PaqueteCampanas.AplicarAsync(db);
        var p1 = await db.Plantillas.SingleAsync(x => x.Nombre == "Facturación web 1 · Planes desde Bs 79");
        var p2 = await db.Plantillas.SingleAsync(x => x.Nombre == "Facturación web 2 · WhatsApp (tarea)");
        Assert.Contains("alta ante Impuestos", p1.Cuerpo);
        Assert.Contains("alta ante Impuestos", p2.Cuerpo);
    }

    // La revisión del servidor tiene que aprobar lo que el paquete instala y rechazar el texto viejo; si no, su OK no dice nada.
    [Fact]
    public async Task La_revision_del_servidor_aprueba_el_texto_nuevo_y_atrapa_el_viejo()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await PaqueteCampanas.AplicarAsync(db);
        var plantillas = await db.Plantillas.Where(p => p.Nombre.StartsWith("Facturación web ") || p.Nombre.StartsWith("Novedades ")).ToListAsync();
        Assert.Equal(5, plantillas.Count);
        Assert.All(plantillas, p => Assert.Null(PaqueteCampanas.ProblemaEnFacturador(p.Nombre, p.Asunto, p.Cuerpo)));

        Assert.NotNull(PaqueteCampanas.ProblemaEnFacturador("Facturación web 3 · Seguimiento", "x", "El alta, las pruebas piloto y la capacitación están incluidas."));
        Assert.NotNull(PaqueteCampanas.ProblemaEnFacturador("Facturación web 1 · Planes desde Bs 79", "Desde Bs 79", "Planes por NIT desde Bs 79."));
    }
}
