using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TiBolivia.Prospeccion.Data;

namespace TiBolivia.Prospeccion.Tests;

public class CampanasCrmTests
{
    [Fact]
    public async Task Cada_rubro_del_CRM_tiene_su_campana_activa_que_lleva_al_registro()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await PaqueteCampanas.AplicarAsync(db);
        var campanas = await db.Campanas.Include(c => c.Pasos).ThenInclude(p => p.Plantilla)
            .Where(c => c.Nombre.StartsWith("Sistema TIBolivia")).ToListAsync();
        Assert.Equal(8, campanas.Count);
        foreach (var c in campanas)
        {
            Assert.True(c.Activa);
            var correos = c.Pasos.Where(p => p.Canal == Domain.Canal.Email).Select(p => p.Plantilla.Cuerpo).ToList();
            Assert.Equal(2, correos.Count);
            Assert.All(correos, cuerpo => Assert.Contains(PaqueteCampanas.UrlRegistroCrm, cuerpo));
            // Una llave sin cerrar en la plantilla saldría tal cual en el correo de la empresa.
            Assert.All(correos, cuerpo => Assert.DoesNotContain("{r.", cuerpo));
            Assert.All(correos, cuerpo => Assert.DoesNotContain("{Url", cuerpo));
            // Desde el 09/12 el sistema es GRATIS y en lo público no va ningún precio, ni la promoción ni la prueba de 15 días.
            Assert.All(correos, cuerpo => Assert.Contains("GRATIS", cuerpo));
            // Desde el 14/12 el sitio dice GRATIS* con la nota: el correo tiene que decir lo mismo que la página a la que lleva.
            Assert.All(correos, cuerpo => Assert.Contains("TIBolivia se reserva el derecho de definir el tiempo del período gratis", cuerpo));
            // Desde el 15/12 el producto se llama «Sistema TIB» (decisión de Waldo); «Sistema TIBolivia» está en ProhibidoEnCampanas.
            Assert.All(correos, cuerpo => Assert.Contains("Sistema TIB", cuerpo));
            foreach (var x in PaqueteCampanas.ProhibidoEnCampanas)
                Assert.All(c.Pasos, p => Assert.DoesNotContain(x, p.Plantilla.Cuerpo + " " + p.Plantilla.Asunto, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Las_reglas_de_inscripcion_nombran_campanas_que_existen()
    {
        var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")));
        var nombres = json.RootElement.GetProperty("Campanas").GetProperty("OtrasAutoInscripciones").EnumerateArray()
            .Select(r => r.GetProperty("Campana").GetString()!).Where(n => n.StartsWith("Sistema TIBolivia")).Distinct().ToList();
        Assert.Equal(8, nombres.Count);
        Assert.All(nombres, n => Assert.Matches(@"^Sistema TIBolivia: prueba gratis \((Farmacias|Tiendas|Ferreterías|Restaurantes|Gimnasios|Inmobiliarias|Condominios|Estaciones de servicio)\)$", n));
    }

    [Fact]
    public async Task El_modulo_del_rubro_se_anuncia_incluido_salvo_los_que_se_suman_al_plan()
    {
        // Planes del 14/12/2026: gimnasio trae su módulo; inmobiliaria, condominios y surtidores se suman al plan aunque sean el rubro.
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await PaqueteCampanas.AplicarAsync(db);
        var c0 = await db.Campanas.Include(x => x.Pasos).ThenInclude(p => p.Plantilla).FirstAsync(x => x.Nombre == "Sistema TIBolivia: prueba gratis (Gimnasios)");
        Assert.All(c0.Pasos.Where(p => p.Canal == Domain.Canal.Email), p => Assert.Contains("incluido el <b>módulo de gimnasio", p.Plantilla.Cuerpo));
        foreach (var (rubro, modulo) in new[] { ("Inmobiliarias", "módulo de inmobiliaria"), ("Condominios", "módulo de condominios"), ("Estaciones de servicio", "módulo de surtidores") })
        {
            var c = await db.Campanas.Include(x => x.Pasos).ThenInclude(p => p.Plantilla).FirstAsync(x => x.Nombre == $"Sistema TIBolivia: prueba gratis ({rubro})");
            Assert.All(c.Pasos.Where(p => p.Canal == Domain.Canal.Email), p => Assert.Contains(modulo + "</b> se suma a su plan", p.Plantilla.Cuerpo));
            Assert.All(c.Pasos, p => Assert.DoesNotContain("incluido", p.Plantilla.Cuerpo, StringComparison.OrdinalIgnoreCase));
        }
        var farmacias = await db.Plantillas.FirstAsync(p => p.Nombre == "CRM Farmacias 1 · Prueba gratis");
        Assert.DoesNotContain("módulo de", farmacias.Cuerpo.Replace("módulo aparte", ""));
    }

    [Fact]
    public async Task Si_la_plantilla_ya_existia_se_le_pone_el_texto_nuevo()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await PaqueteCampanas.AplicarAsync(db);
        var vieja = await db.Plantillas.FirstAsync(p => p.Nombre == "CRM Farmacias 1 · Prueba gratis");
        vieja.Cuerpo = "Pruébelo gratis 15 días; después, US$ 20 al mes";
        await db.SaveChangesAsync();
        await PaqueteCampanas.AplicarAsync(db);
        var nueva = (await db.Plantillas.FirstAsync(p => p.Nombre == "CRM Farmacias 1 · Prueba gratis")).Cuerpo;
        Assert.Contains("GRATIS", nueva);
        Assert.DoesNotContain("15 días", nueva);
    }
}
