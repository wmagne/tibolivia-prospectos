using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TiBolivia.Prospeccion.Data;
using TiBolivia.Prospeccion.Domain;

namespace TiBolivia.Prospeccion.Tests;

public class CampanasWhatsAppSistemaTests
{
    private static readonly string[] ConModuloIncluido = ["Gimnasios"];
    private static readonly string[] ConModuloQueSeSuma = ["Condominios", "Estaciones de servicio"];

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
    public async Task El_primer_mensaje_es_una_pregunta_sin_enlace_y_el_segundo_lleva_el_registro()
    {
        foreach (var c in await CampanasAsync())
        {
            var pasos = c.Pasos.OrderBy(p => p.Orden).Select(p => p.Plantilla.Cuerpo).ToList();
            // Un primer mensaje con enlace a un desconocido es lo que más se reporta como spam.
            Assert.DoesNotContain("http", pasos[0]);
            Assert.Contains("?", pasos[0]);
            if (!c.Nombre.Contains("Condominios") && !c.Nombre.Contains("Estaciones")) Assert.Contains(PaqueteCampanas.UrlRegistroCrm, pasos[1]);
            Assert.Contains("no le vuelvo a escribir", pasos[1]);
        }
    }

    [Fact]
    public async Task Ningun_mensaje_dice_precios_ni_lo_que_todavia_no_se_puede_anunciar()
    {
        foreach (var c in await CampanasAsync())
            foreach (var p in c.Pasos)
                foreach (var x in PaqueteCampanas.ProhibidoEnCampanas)
                    Assert.DoesNotContain(x, p.Plantilla.Cuerpo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Tiendas_y_restaurantes_anuncian_la_venta_sin_internet_sin_prometer_facturas()
    {
        // Publicada en el CRM el 09/12: solo el punto de venta; la factura sin internet todavía no existe.
        foreach (var c in (await CampanasAsync()).Where(c => c.Nombre.Contains("Tiendas") || c.Nombre.Contains("Restaurantes")))
        {
            Assert.Contains(c.Pasos, p => p.Plantilla.Cuerpo.Contains("se corta el internet"));
            Assert.All(c.Pasos, p => Assert.DoesNotContain("factura", p.Plantilla.Cuerpo, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public async Task El_modulo_del_rubro_viene_incluido_y_el_de_planillas_es_aparte()
    {
        // Desde el 10/12/2026 el escalón trae el módulo del rubro; recursos humanos se sigue cobrando aparte.
        var campanas = await CampanasAsync();
        foreach (var c in campanas.Where(c => ConModuloIncluido.Any(m => c.Nombre.Contains(m))))
        {
            Assert.Contains(c.Pasos, p => p.Plantilla.Cuerpo.Contains("incluido el módulo de"));
            Assert.All(c.Pasos, p => Assert.DoesNotContain("es aparte", p.Plantilla.Cuerpo));
        }
        // Desde el 14/12/2026 condominios y surtidores se suman al plan aunque sean el rubro: prometerlos incluidos es prometer algo que se cobra.
        foreach (var c in campanas.Where(c => ConModuloQueSeSuma.Any(m => c.Nombre.Contains(m))))
        {
            Assert.Contains(c.Pasos, p => p.Plantilla.Cuerpo.Contains("se suma a su plan"));
            Assert.All(c.Pasos, p => Assert.DoesNotContain("incluido", p.Plantilla.Cuerpo, StringComparison.OrdinalIgnoreCase));
        }
        var planillas = campanas.Single(c => c.Nombre.Contains("Seguridad y limpieza"));
        Assert.Contains(planillas.Pasos, p => p.Plantilla.Cuerpo.Contains("recursos humanos es aparte"));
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

    [Fact]
    public async Task Cada_enlace_al_registro_dice_de_que_campana_y_medio_viene()
    {
        // El CRM guarda utm_source y utm_campaign con cada registro: un enlace sin ellos es un registro que nadie sabe de dónde vino.
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await PaqueteCampanas.AplicarAsync(db);
        var plantillas = await db.Plantillas.Where(p => p.Nombre.StartsWith("CRM ") || p.Nombre.StartsWith("WhatsApp Sistema ")).ToListAsync();
        Assert.NotEmpty(plantillas);
        var enlaces = 0;
        foreach (var p in plantillas)
        {
            var partes = p.Cuerpo.Split(PaqueteCampanas.UrlRegistroCrm);
            foreach (var resto in partes.Skip(1))
            {
                enlaces++;
                Assert.StartsWith("?utm_source=", resto);
                var hasta = resto.IndexOfAny([' ', '"', '<']);
                var url = hasta < 0 ? resto : resto[..hasta];
                Assert.Contains("utm_medium=prospeccion", url);
                Assert.Matches("utm_campaign=sistema-[a-z0-9-]+$", url);
            }
        }
        Assert.True(enlaces >= 24, $"Solo {enlaces} enlaces al registro");
    }
}
