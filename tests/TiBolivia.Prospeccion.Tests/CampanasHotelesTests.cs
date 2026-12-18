using Microsoft.EntityFrameworkCore;
using TiBolivia.Prospeccion.Data;

namespace TiBolivia.Prospeccion.Tests;

public class CampanasHotelesTests
{
    // Waldo aprobó el 18/12 cambiar la campaña de hoteles a GRATIS* sin plazo: el «piloto de 60 días» ponía un plazo al período
    // gratis, y Migración, reservas directas y QR en el hotel son cosas que el rubro Hotel del CRM todavía no hace.
    private static readonly string[] YaNoSeDice = ["60 días", "piloto", "Migración", "reservas directas", "Cobro con QR", "cobro con QR"];

    private static AppDbContext Base() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task Los_textos_de_hoteles_dicen_GRATIS_sin_plazo_ni_promesas_que_el_sistema_no_cumple()
    {
        var db = Base();
        await PaqueteCampanas.AplicarAsync(db);
        var plantillas = await db.Plantillas.Where(p => p.Nombre.StartsWith("Hoteles ")).ToListAsync();
        Assert.Equal(4, plantillas.Count);
        foreach (var p in plantillas)
            foreach (var x in YaNoSeDice)
                Assert.DoesNotContain(x, p.Asunto + " " + p.Cuerpo);
        foreach (var p in plantillas.Where(p => !p.Nombre.StartsWith("Hoteles 4")))
        {
            Assert.Contains("GRATIS*", p.Cuerpo);
            Assert.Contains("*TIBolivia se reserva el derecho de definir el tiempo del período gratis.", p.Cuerpo);
        }
        Assert.All(plantillas.Where(p => p.Canal == Domain.Canal.Email), p => Assert.Contains("{{BotonesContacto}}", p.Cuerpo));
        var servicio = await db.Servicios.SingleAsync(s => s.Nombre == "Sistema para hoteles y hostales");
        foreach (var x in YaNoSeDice) Assert.DoesNotContain(x, servicio.Descripcion);
    }

    // En el servidor las plantillas y el servicio ya existen con el texto viejo: el nuevo tiene que reemplazarlo sin crear otra
    // campaña, para que nadie reciba de nuevo un paso que ya recibió.
    [Fact]
    public async Task El_texto_nuevo_reemplaza_al_guardado_sin_duplicar_la_campana()
    {
        var db = Base();
        db.Servicios.Add(new Domain.Servicio { Nombre = "Sistema para hoteles y hostales", Descripcion = "reportes a Migración" });
        db.Plantillas.Add(new Domain.Plantilla { Nombre = "Hoteles 1 · Presentación", Canal = Domain.Canal.Email, Asunto = "viejo", Cuerpo = "piloto gratuito de 60 días" });
        db.Plantillas.Add(new Domain.Plantilla { Nombre = "Hoteles 4 · Llamada (tarea)", Canal = Domain.Canal.Tarea, Asunto = "viejo", Cuerpo = "con 60 días de prueba gratis" });
        await db.SaveChangesAsync();
        await PaqueteCampanas.AplicarAsync(db);
        await PaqueteCampanas.AplicarAsync(db);
        Assert.Equal(1, await db.Campanas.CountAsync(c => c.Nombre == "Hoteles y hostales: sistema hotelero en la nube"));
        Assert.Equal(4, await db.Plantillas.CountAsync(p => p.Nombre.StartsWith("Hoteles ")));
        Assert.DoesNotContain("60 días", (await db.Plantillas.SingleAsync(p => p.Nombre == "Hoteles 1 · Presentación")).Cuerpo);
        Assert.DoesNotContain("60 días", (await db.Plantillas.SingleAsync(p => p.Nombre == "Hoteles 4 · Llamada (tarea)")).Cuerpo);
        Assert.DoesNotContain("Migración", (await db.Servicios.SingleAsync(s => s.Nombre == "Sistema para hoteles y hostales")).Descripcion);
    }
}
