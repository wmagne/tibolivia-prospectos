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
        Assert.Equal(6, campanas.Count);
        foreach (var c in campanas)
        {
            Assert.True(c.Activa);
            var correos = c.Pasos.Where(p => p.Canal == Domain.Canal.Email).Select(p => p.Plantilla.Cuerpo).ToList();
            Assert.Equal(2, correos.Count);
            Assert.All(correos, cuerpo => Assert.Contains(PaqueteCampanas.UrlRegistroCrm, cuerpo));
            // Una llave sin cerrar en la plantilla saldría tal cual en el correo de la empresa.
            Assert.All(correos, cuerpo => Assert.DoesNotContain("{r.", cuerpo));
        }
    }

    [Fact]
    public void Las_reglas_de_inscripcion_nombran_campanas_que_existen()
    {
        var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")));
        var nombres = json.RootElement.GetProperty("Campanas").GetProperty("OtrasAutoInscripciones").EnumerateArray()
            .Select(r => r.GetProperty("Campana").GetString()!).Where(n => n.StartsWith("Sistema TIBolivia")).Distinct().ToList();
        Assert.Equal(6, nombres.Count);
        Assert.All(nombres, n => Assert.Matches(@"^Sistema TIBolivia: prueba gratis \((Farmacias|Tiendas|Ferreterías|Restaurantes|Gimnasios|Inmobiliarias)\)$", n));
    }
}
