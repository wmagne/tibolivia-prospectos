using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TiBolivia.Prospeccion.Data;
using TiBolivia.Prospeccion.Domain;
using TiBolivia.Prospeccion.Services;
using TiBolivia.Prospeccion.Webhooks;

namespace TiBolivia.Prospeccion.Tests;

/// <summary>Con la bandeja del CRM conectada, prospectos no contesta ni avisa a los nuevos ni a los que vienen de un anuncio.</summary>
public class BandejaCrmTests
{
    private static (AppDbContext Db, IServiceProvider Sp) Crear(bool crmActivo)
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var sc = new ServiceCollection();
        sc.Configure<WhatsAppOptions>(o => o.NuevosYAnunciosLosAtiendeElCrm = crmActivo);
        // Sin enviador de WhatsApp ni avisos registrados: si el código intentara contestar o avisar, la prueba fallaría.
        return (db, sc.BuildServiceProvider());
    }

    [Fact]
    public async Task Un_numero_nuevo_solo_se_registra()
    {
        var (db, sp) = Crear(crmActivo: true);
        await WhatsAppWebhook.ProcesarEntranteAsync(db, sp, "59170000001", "wamid.1", "Hola, quiero información", NullLogger.Instance, default);
        var p = await db.Prospectos.Include(x => x.Mensajes).Include(x => x.Interacciones).SingleAsync();
        Assert.Equal("WhatsApp entrante", p.Origen);
        Assert.Single(p.Mensajes);
        Assert.Contains(p.Interacciones, i => i.Detalle.Contains("bandeja del CRM"));
    }

    [Fact]
    public async Task Un_prospecto_que_escribe_desde_un_anuncio_no_cambia_de_estado()
    {
        var (db, sp) = Crear(crmActivo: true);
        db.Prospectos.Add(new Prospecto { Empresa = "Empresa SRL", Telefono = "59170000002" });
        await db.SaveChangesAsync();
        await WhatsAppWebhook.ProcesarEntranteAsync(db, sp, "59170000002", "wamid.2", "Vi su anuncio", NullLogger.Instance, default, desdeAnuncio: true);
        var p = await db.Prospectos.SingleAsync();
        Assert.Equal(EstadoProspecto.Nuevo, p.Estado);
        Assert.Contains(await db.Interacciones.ToListAsync(), i => i.Detalle.StartsWith("Escribió desde un anuncio"));
    }

    [Fact]
    public async Task Mientras_el_CRM_no_este_conectado_prospectos_atiende_como_siempre()
    {
        var (db, sp) = Crear(crmActivo: false);
        // Sigue de largo hacia la respuesta automática, que necesita el enviador de WhatsApp (no registrado aquí).
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            WhatsAppWebhook.ProcesarEntranteAsync(db, sp, "59170000003", "wamid.3", "Hola", NullLogger.Instance, default));
    }
}
