using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TiBolivia.Prospeccion.Data;

namespace TiBolivia.Prospeccion.Tests;

public class CampanasPromoQrTests
{
    // Waldo aprobó el 18/12 la promoción del QR (PLANES.md 17/12/2026 (5)) en el primer correo de cada rubro, en el guion de
    // llamada y en las tareas de WhatsApp del Sistema TIB. La promoción es de los planes mensuales: el plan gratis sigue sin
    // plazo, y un correo que diga «3 meses gratis» promete algo que TIBolivia no dio.
    private static readonly Regex PlazoDelGratis = new(
        @"gratis\W{0,3}(por|durante|hasta)\s|\d+\s*(días|meses|semanas)\s*(de\s+)?(prueba\s+)?gratis|meses\s+gratis",
        RegexOptions.IgnoreCase);

    private static async Task<List<Domain.Plantilla>> PlantillasDelSistemaAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await PaqueteCampanas.AplicarAsync(db);
        return await db.Plantillas.Where(p => p.Nombre.StartsWith("CRM ") || p.Nombre.StartsWith("WhatsApp Sistema ")).ToListAsync();
    }

    [Fact]
    public async Task El_primer_correo_el_guion_y_el_whatsapp_traen_la_promocion_con_su_nota()
    {
        var plantillas = await PlantillasDelSistemaAsync();
        var primeros = plantillas.Where(p => p.Nombre.StartsWith("CRM ") && p.Nombre.EndsWith(" 1 · Prueba gratis")).ToList();
        Assert.Equal(8, primeros.Count);
        Assert.All(primeros, p =>
        {
            Assert.Contains(PaqueteCampanas.PromoQrMensual, p.Cuerpo);
            Assert.Contains("**Para empresas nuevas, una vez por empresa. No aplica al QR externo.", p.Cuerpo);
            Assert.Contains("*TIBolivia se reserva el derecho de definir el tiempo del período gratis.", p.Cuerpo);
        });
        var guiones = plantillas.Where(p => p.Nombre.EndsWith(" 3 · Llamada (tarea)")).ToList();
        Assert.Equal(primeros.Count, guiones.Count);
        Assert.All(guiones, p => Assert.Contains(PaqueteCampanas.FrasePromoQrHablada, p.Cuerpo));
        // Condominios y surtidores no hablan del plan gratis (su módulo se suma al plan): la promoción va donde se dice GRATIS.
        var seguimientosWhatsApp = plantillas.Where(p => p.Nombre.StartsWith("WhatsApp Sistema ") && p.Nombre.EndsWith(" 2 (tarea)")
            && p.Cuerpo.Contains("GRATIS")).ToList();
        Assert.Equal(4, seguimientosWhatsApp.Count);
        Assert.All(seguimientosWhatsApp, p => Assert.Contains(PaqueteCampanas.FrasePromoQrHablada, p.Cuerpo));
    }

    [Fact]
    public async Task Ningun_texto_del_Sistema_le_pone_plazo_al_plan_gratis()
    {
        foreach (var p in await PlantillasDelSistemaAsync())
            Assert.False(PlazoDelGratis.IsMatch(p.Asunto + " " + p.Cuerpo), $"{p.Nombre} le pone plazo al plan gratis");
        Assert.True(PlazoDelGratis.IsMatch("Use el sistema 3 meses gratis"));
        Assert.True(PlazoDelGratis.IsMatch("Es gratis por 90 días"));
    }
}
