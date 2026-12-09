using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SmartPantry.Preferencias;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Xunit;

namespace SmartPantry.Despensa;

/// <summary>
/// Reglas del servicio de dominio de vencimientos (RF-13/RF-15) con repositorios
/// falsos: selección de ítems, umbral por usuario, mensajes e idempotencia.
/// </summary>
public class VencimientoManager_Tests
{
    private readonly IRepository<AdvertenciaVencimiento, Guid> _advertencias =
        Substitute.For<IRepository<AdvertenciaVencimiento, Guid>>();

    private readonly IRepository<DespensaItem, Guid> _items =
        Substitute.For<IRepository<DespensaItem, Guid>>();

    private readonly IRepository<PreferenciaAlimentaria, Guid> _preferencias =
        Substitute.For<IRepository<PreferenciaAlimentaria, Guid>>();

    private readonly IAsyncQueryableExecuter _ejecutor =
        new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());

    private readonly List<AdvertenciaVencimiento> _advertenciasGuardadas = [];
    private readonly List<DespensaItem> _itemsDisponibles = [];
    private readonly List<PreferenciaAlimentaria> _preferenciasGuardadas = [];
    private readonly VencimientoManager _manager;

    private static readonly DateTime Hoy = new(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);

    public VencimientoManager_Tests()
    {
        _items.GetQueryableAsync().Returns(_ => Task.FromResult(_itemsDisponibles.AsQueryable()));
        _items.AsyncExecuter.Returns(_ejecutor);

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

        _manager = new VencimientoManager(_advertencias, _items, _preferencias);
        _manager.LazyServiceProvider = new AbpLazyServiceProvider(
            new ServiceCollection().AddSingleton(_ejecutor).BuildServiceProvider());
    }

    [Fact]
    public async Task Deberia_Seleccionar_Disponibles_Y_Con_Advertencia_Activa()
    {
        var disponible = AgregarItem(EstadoItemDespensa.Disponible, null);
        var consumido = AgregarItem(EstadoItemDespensa.Consumido, null);
        var consumidoConAdvertencia = AgregarItem(EstadoItemDespensa.Consumido, null);
        AgregarAdvertencia(consumidoConAdvertencia.Id, activa: true);

        var ids = await _manager.ObtenerIdsDeItemsAProcesarAsync();

        ids.ShouldContain(disponible.Id);
        ids.ShouldContain(consumidoConAdvertencia.Id);
        ids.ShouldNotContain(consumido.Id);
    }

    [Fact]
    public async Task Deberia_Insertar_Advertencia_Para_Item_Proximo_A_Vencer()
    {
        var item = AgregarItem(EstadoItemDespensa.Disponible, Hoy.AddDays(2));

        await _manager.ProcesarItemAsync(item, Hoy);

        var advertencia = _advertenciasGuardadas.ShouldHaveSingleItem();
        advertencia.DespensaItemId.ShouldBe(item.Id);
        advertencia.Activa.ShouldBeTrue();
        advertencia.FechaVencimiento.ShouldBe(item.FechaVencimiento!.Value.Date);
        advertencia.Mensaje.ShouldBe($"El producto vencerá el {item.FechaVencimiento:dd/MM/yyyy}.");
    }

    [Fact]
    public async Task Deberia_Usar_El_Umbral_Configurado_Por_El_Usuario()
    {
        var usuarioId = Guid.NewGuid();
        var preferencias = new PreferenciaAlimentaria(Guid.NewGuid(), usuarioId);
        preferencias.Actualizar([], [], true, 10);
        _preferenciasGuardadas.Add(preferencias);

        var item = AgregarItem(EstadoItemDespensa.Disponible, Hoy.AddDays(5), usuarioId: usuarioId);

        await _manager.ProcesarItemAsync(item, Hoy);

        _advertenciasGuardadas.ShouldHaveSingleItem().Activa.ShouldBeTrue();
    }

    [Fact]
    public async Task Deberia_Usar_El_Umbral_Por_Defecto_Cuando_No_Hay_Preferencias()
    {
        var lejano = AgregarItem(EstadoItemDespensa.Disponible, Hoy.AddDays(4));

        await _manager.ProcesarItemAsync(lejano, Hoy);

        _advertenciasGuardadas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Deberia_No_Hacer_Nada_Si_El_Item_No_Tiene_Fecha()
    {
        var item = AgregarItem(EstadoItemDespensa.Disponible, null);

        await _manager.ProcesarItemAsync(item, Hoy);

        _advertenciasGuardadas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Deberia_Desactivar_La_Advertencia_Cuando_El_Item_Ya_No_Esta_Disponible()
    {
        var item = AgregarItem(EstadoItemDespensa.Consumido, Hoy.AddDays(1));
        var advertencia = AgregarAdvertencia(item.Id, activa: true);

        await _manager.ProcesarItemAsync(item, Hoy);

        advertencia.Activa.ShouldBeFalse();
        advertencia.Mensaje.ShouldBe("El ítem ya no está disponible.");
        await _advertencias.Received(1).UpdateAsync(
            advertencia, Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Deberia_Desactivar_La_Advertencia_Si_La_Fecha_Es_Lejana()
    {
        var item = AgregarItem(EstadoItemDespensa.Disponible, Hoy.AddDays(30));
        var advertencia = AgregarAdvertencia(item.Id, activa: true);

        await _manager.ProcesarItemAsync(item, Hoy);

        advertencia.Activa.ShouldBeFalse();
        advertencia.Mensaje.ShouldBe("El producto tiene fecha lejana.");
    }

    [Fact]
    public async Task Deberia_Ser_Idempotente_Cuando_La_Advertencia_Ya_Esta_Al_Dia()
    {
        var item = AgregarItem(EstadoItemDespensa.Disponible, Hoy.AddDays(2));
        var advertencia = new AdvertenciaVencimiento
        {
            DespensaItemId = item.Id,
            Activa = true,
            FechaVencimiento = item.FechaVencimiento!.Value.Date,
            Mensaje = $"El producto vencerá el {item.FechaVencimiento:dd/MM/yyyy}."
        };
        _advertenciasGuardadas.Add(advertencia);

        await _manager.ProcesarItemAsync(item, Hoy);

        _advertenciasGuardadas.Count.ShouldBe(1);
        await _advertencias.DidNotReceive().UpdateAsync(
            Arg.Any<AdvertenciaVencimiento>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await _advertencias.DidNotReceive().InsertAsync(
            Arg.Any<AdvertenciaVencimiento>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Deberia_Reactivar_Y_Actualizar_La_Advertencia_Si_Cambia_La_Fecha()
    {
        var item = AgregarItem(EstadoItemDespensa.Disponible, Hoy.AddDays(1));
        var advertencia = AgregarAdvertencia(item.Id, activa: false, fechaVencimiento: Hoy.AddDays(20));

        await _manager.ProcesarItemAsync(item, Hoy);

        advertencia.Activa.ShouldBeTrue();
        advertencia.FechaVencimiento.ShouldBe(item.FechaVencimiento!.Value.Date);
        advertencia.Mensaje.ShouldBe($"El producto vencerá el {item.FechaVencimiento:dd/MM/yyyy}.");
        await _advertencias.Received(1).UpdateAsync(
            advertencia, Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(-1, "¡El producto está vencido!")]
    [InlineData(0, "El producto vence hoy.")]
    public async Task Deberia_Informar_El_Mensaje_Segun_La_Fecha(int desplazamiento, string esperado)
    {
        var item = AgregarItem(EstadoItemDespensa.Disponible, Hoy.AddDays(desplazamiento));

        await _manager.ProcesarItemAsync(item, Hoy);

        _advertenciasGuardadas.ShouldHaveSingleItem().Mensaje.ShouldBe(esperado);
    }

    private DespensaItem AgregarItem(
        EstadoItemDespensa estado,
        DateTime? fechaVencimiento,
        Guid? usuarioId = null)
    {
        var item = new DespensaItem(
            Guid.NewGuid(),
            usuarioId ?? Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            fechaVencimiento)
        {
            Estado = estado
        };

        _itemsDisponibles.Add(item);
        return item;
    }

    private AdvertenciaVencimiento AgregarAdvertencia(
        Guid itemId,
        bool activa,
        DateTime? fechaVencimiento = null)
    {
        var advertencia = new AdvertenciaVencimiento
        {
            DespensaItemId = itemId,
            Activa = activa,
            Mensaje = "anterior",
            FechaVencimiento = fechaVencimiento ?? Hoy
        };

        _advertenciasGuardadas.Add(advertencia);
        return advertencia;
    }
}
