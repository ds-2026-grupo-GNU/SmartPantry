using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SmartPantry.Application.Tests.TestSupport;
using SmartPantry.Preferencias;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Threading;
using Volo.Abp.Uow;
using Xunit;

namespace SmartPantry.Despensa;

/// <summary>
/// Verifica la orquestación del worker de vencimientos: resuelve dependencias desde
/// el alcance, procesa cada ítem en su unidad de trabajo y saltea los inexistentes.
/// No usa base de datos: los repositorios son dobles en memoria.
/// </summary>
public class VencimientosWorkerTests
{
    private readonly IRepository<DespensaItem, Guid> _items =
        Substitute.For<IRepository<DespensaItem, Guid>>();

    private readonly IRepository<AdvertenciaVencimiento, Guid> _advertencias =
        Substitute.For<IRepository<AdvertenciaVencimiento, Guid>>();

    private readonly IRepository<PreferenciaAlimentaria, Guid> _preferencias =
        Substitute.For<IRepository<PreferenciaAlimentaria, Guid>>();

    private readonly IUnitOfWorkManager _uowManager = Substitute.For<IUnitOfWorkManager>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    private readonly IAsyncQueryableExecuter _ejecutor = PruebasUnitariasHelper.CrearEjecutor();
    private readonly List<DespensaItem> _itemsGuardados = [];
    private readonly List<AdvertenciaVencimiento> _advertenciasGuardadas = [];
    private readonly List<PreferenciaAlimentaria> _preferenciasGuardadas = [];

    private static readonly DateTime Hoy = DateTime.UtcNow.Date;

    public VencimientosWorkerTests()
    {
        _items.GetQueryableAsync().Returns(_ => Task.FromResult(_itemsGuardados.AsQueryable()));
        _items.AsyncExecuter.Returns(_ejecutor);
        _items
            .FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(
                _itemsGuardados.FirstOrDefault(x => x.Id == ci.Arg<Guid>())));

        _advertencias.GetQueryableAsync()
            .Returns(_ => Task.FromResult(_advertenciasGuardadas.AsQueryable()));
        _advertencias.AsyncExecuter.Returns(_ejecutor);
        _advertencias
            .InsertAsync(Arg.Any<AdvertenciaVencimiento>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _advertenciasGuardadas.Add(ci.Arg<AdvertenciaVencimiento>());
                return Task.FromResult(ci.Arg<AdvertenciaVencimiento>());
            });
        _advertencias
            .UpdateAsync(Arg.Any<AdvertenciaVencimiento>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(ci.Arg<AdvertenciaVencimiento>()));

        _preferencias.GetQueryableAsync()
            .Returns(_ => Task.FromResult(_preferenciasGuardadas.AsQueryable()));
        _preferencias.AsyncExecuter.Returns(_ejecutor);

        _uowManager
            .Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>())
            .Returns(_uow);
    }

    [Fact]
    public async Task Deberia_Procesar_Los_Items_Seleccionados_En_Su_Unidad_De_Trabajo()
    {
        var proximo = AgregarItem(EstadoItemDespensa.Disponible, Hoy.AddDays(1));
        var lejano = AgregarItem(EstadoItemDespensa.Disponible, Hoy.AddDays(30));

        await EjecutarAsync();

        var advertencia = _advertenciasGuardadas.ShouldHaveSingleItem();
        advertencia.DespensaItemId.ShouldBe(proximo.Id);
        _advertenciasGuardadas.ShouldNotContain(x => x.DespensaItemId == lejano.Id);
        _uowManager.Received().Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>());
        await _uow.Received(3).CompleteAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Deberia_Reactivar_La_Advertencia_De_Un_Item_Consumido()
    {
        var consumido = AgregarItem(EstadoItemDespensa.Consumido, Hoy.AddDays(1));
        var advertencia = new AdvertenciaVencimiento
        {
            DespensaItemId = consumido.Id,
            Activa = true,
            Mensaje = "anterior",
            FechaVencimiento = Hoy
        };
        _advertenciasGuardadas.Add(advertencia);

        await EjecutarAsync();

        advertencia.Activa.ShouldBeFalse();
        advertencia.Mensaje.ShouldBe("El ítem ya no está disponible.");
    }

    [Fact]
    public async Task Deberia_Saltear_Una_Advertencia_Cuyo_Item_Dejo_De_Existir()
    {
        var eliminado = Guid.NewGuid();
        _advertenciasGuardadas.Add(new AdvertenciaVencimiento
        {
            DespensaItemId = eliminado,
            Activa = true,
            Mensaje = "huérfana",
            FechaVencimiento = Hoy
        });

        await EjecutarAsync();

        _advertenciasGuardadas.Count.ShouldBe(1);
        _advertenciasGuardadas[0].Mensaje.ShouldBe("huérfana");
    }

    private async Task EjecutarAsync()
    {
        var manager = new VencimientoManager(_advertencias, _items, _preferencias);
        manager.LazyServiceProvider = new AbpLazyServiceProvider(
            new ServiceCollection().AddSingleton(_ejecutor).BuildServiceProvider());

        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddSingleton(_items);
        servicios.AddSingleton(manager);
        servicios.AddSingleton(_uowManager);

        var provider = servicios.BuildServiceProvider();
        var worker = new WorkerExpuesto(new AbpAsyncTimer(), Substitute.For<IServiceScopeFactory>());
        worker.LazyServiceProvider = new AbpLazyServiceProvider(provider);

        await worker.EjecutarAsync(new PeriodicBackgroundWorkerContext(provider));
    }

    private DespensaItem AgregarItem(EstadoItemDespensa estado, DateTime? fechaVencimiento)
    {
        var item = new DespensaItem(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            fechaVencimiento)
        {
            Estado = estado
        };

        _itemsGuardados.Add(item);
        return item;
    }

    private sealed class WorkerExpuesto : VencimientosWorker
    {
        public WorkerExpuesto(AbpAsyncTimer timer, IServiceScopeFactory scopeFactory)
            : base(timer, scopeFactory)
        {
        }

        public Task EjecutarAsync(PeriodicBackgroundWorkerContext context) => DoWorkAsync(context);
    }
}
