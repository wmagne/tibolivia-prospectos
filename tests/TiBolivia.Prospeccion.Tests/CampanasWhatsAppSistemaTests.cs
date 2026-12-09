using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TiBolivia.Prospeccion.Data;
using TiBolivia.Prospeccion.Domain;

namespace TiBolivia.Prospeccion.Tests;

public class CampanasWhatsAppSistemaTests
{
    private static readonly string[] ConModulo = ["Gimnasios", "Condominios", "Estaciones de servicio", "Seguridad y limpieza"];

    private static async Task<List<Campana>> CampanasAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await PaqueteCampanas.AplicarAsync(db);
        return await db.Campanas.Include(c => c.Pasos).ThenInclude(p => p.Plantilla)
            .Where(c => c.Nombre.StartsWith(PaqueteCampanas.PrefijoWhatsAppSistema)).ToListAsync();
    }

    [Fact]
    public async Task Cada_segmento_tiene_su_campana_de_tareas_con_boton_de_WhatsApp()
    {
        var campanas = await CampanasAsync();
        Assert.Equal(6, campanas.Count);
        foreach (var c in campanas)
        {
            Assert.True(c.Activa);
            Assert.Equal(2, c.Pasos.Count);
            // Solo tareas: el comercial lo manda desde su celular; nada sale solo por la API de Meta.
            Assert.All(c.Pasos, p => Assert.Equal(Canal.Tarea, p.Canal));
            // La página de tareas muestra el botón WhatsApp solo si el título dice «WhatsApp».
            Assert.All(c.Pasos, p => Assert.Contains("WhatsApp", p.Plantilla.Asunto));
            Assert.All(c.Pasos, p => Assert.DoesNotContain("{s.", p.Plantilla.Cuerpo));
        }
    }

    [Fact]
    public async Task La_promocion_de_US_10_no_se_ofrece_a_los_rubros_que_pagan_modulo_aparte()
    {
        foreach (var c in await CampanasAsync())
        {
            var textos = c.Pasos.Select(p => p.Plantilla.Cuerpo).ToList();
            var conModulo = ConModulo.Any(m => c.Nombre.Contains(m));
            if (conModulo) Assert.All(textos, t => Assert.DoesNotContain("15/12", t));
            else Assert.Contains(textos, t => t.Contains("US$ 20"));
        }
    }

    [Fact]
    public void La_frase_del_precio_deja_la_promocion_el_16_de_diciembre()
    {
        Assert.Contains("US$ 10", PaqueteCampanas.PrecioWhatsAppSistema(new DateTime(2026, 12, 16, 3, 30, 0, DateTimeKind.Utc)));
        var despues = PaqueteCampanas.PrecioWhatsAppSistema(new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc));
        Assert.DoesNotContain("US$ 10", despues);
        Assert.Contains("US$ 20 al mes", despues);
    }

    [Fact]
    public async Task Las_reglas_van_al_celular_y_nombran_campanas_que_existen()
    {
        var existentes = (await CampanasAsync()).Select(c => c.Nombre).ToHashSet();
        var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")));
        var reglas = json.RootElement.GetProperty("Campanas").GetProperty("OtrasAutoInscripciones").EnumerateArray()
            .Where(r => r.GetProperty("Campana").GetString()!.StartsWith(PaqueteCampanas.PrefijoWhatsAppSistema)).ToList();
        Assert.Equal(6, reglas.Count);
        foreach (var r in reglas)
        {
            Assert.Contains(r.GetProperty("Campana").GetString()!, existentes);
            Assert.Equal("Celular", r.GetProperty("Destino").GetString());
            // Con palabras clave la regla es específica: corre antes que el WhatsApp general y le saca estos prospectos.
            Assert.False(string.IsNullOrWhiteSpace(r.GetProperty("Contiene").GetString()));
            // Pocas por día: cada respuesta la atiende una persona y el número no debe parecer spam.
            Assert.InRange(r.GetProperty("MaximoPorDia").GetInt32(), 1, 10);
        }
    }
}
