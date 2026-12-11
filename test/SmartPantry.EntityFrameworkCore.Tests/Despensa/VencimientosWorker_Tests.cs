using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using SmartPantry.EntityFrameworkCore;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Threading;
using Volo.Abp.Users;
using Xunit;

namespace SmartPantry.Despensa;

/// <summary>
/// RF-15 sobre la base real: se ejecuta dos veces el worker de vencimientos y se
/// comprueba que sólo queda una advertencia por ítem (sin duplicados ni escrituras repetidas).
/// </summary>
public class VencimientosWorker_Tests : SmartPantryEntityFrameworkCoreTestBase
{
    private readonly IRepository<DespensaItem, Guid> _items;
    private readonly IRepository<AdvertenciaVencimiento, Guid> _advertencias;

    public VencimientosWorker_Tests()
    {
        _items = GetRequiredService<IRepository<DespensaItem, Guid>>();
        _advertencias = GetRequiredService<IRepository<AdvertenciaVencimiento, Guid>>();
    }

    [Fact]
    public async Task Deberia_No_Duplicar_Advertencias_Al_Ejecutar_El_Worker_Dos_Veces()
    {
        var itemId = await CrearItemProximoAVencerAsync();

        await EjecutarWorkerAsync();
        var primera = await ObtenerAdvertenciasDelItemAsync(itemId);
        await EjecutarWorkerAsync();

        var advertencias = await ObtenerAdvertenciasDelItemAsync(itemId);

        primera.Count.ShouldBe(1);
        advertencias.Count.ShouldBe(1);
        advertencias[0].Id.ShouldBe(primera[0].Id);
        advertencias[0].Activa.ShouldBeTrue();
        advertencias[0].FechaCalculo.ShouldBe(primera[0].FechaCalculo);
    }

    private Task<Guid> CrearItemProximoAVencerAsync()
    {
        var usuarioId = GetRequiredService<ICurrentUser>().GetId();

        return WithUnitOfWorkAsync(async () =>
        {
            var item = await _items.InsertAsync(new DespensaItem
            {
                PropietarioId = usuarioId,
                ProductoId = Guid.NewGuid(),
                Estado = EstadoItemDespensa.Disponible,
                FechaVencimiento = DateTime.UtcNow.Date.AddDays(1)
            }, autoSave: true);

            return item.Id;
        });
    }

    private Task<System.Collections.Generic.List<AdvertenciaVencimiento>> ObtenerAdvertenciasDelItemAsync(Guid itemId)
    {
        return WithUnitOfWorkAsync(async () =>
            await _advertencias.GetListAsync(x => x.DespensaItemId == itemId));
    }

    // DoWorkAsync es protegido: el test invoca la misma corrida que dispara el temporizador,
    // usando un alcance real del contenedor de la aplicación.
    private async Task EjecutarWorkerAsync()
    {
        var worker = new VencimientosWorker(
            new AbpAsyncTimer(),
            ServiceProvider.GetRequiredService<IServiceScopeFactory>());
        worker.LazyServiceProvider = new Volo.Abp.DependencyInjection.AbpLazyServiceProvider(ServiceProvider);

        var metodo = typeof(VencimientosWorker).GetMethod(
            "DoWorkAsync",
            BindingFlags.Instance | BindingFlags.NonPublic);

        using (var scope = ServiceProvider.CreateScope())
        {
            var contexto = new PeriodicBackgroundWorkerContext(scope.ServiceProvider);
            await (Task)metodo!.Invoke(worker, [contexto])!;
        }
    }
}
