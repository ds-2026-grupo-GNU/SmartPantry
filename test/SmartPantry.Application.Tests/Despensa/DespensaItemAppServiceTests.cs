using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SmartPantry.Application.Tests.TestSupport;
using SmartPantry.Preferencias;
using SmartPantry.Productos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Xunit;

namespace SmartPantry.Despensa;

/// <summary>
/// Pruebas unitarias del AppService de despensa: propiedad de los datos, notas,
/// vencimientos y evaluación de preferencias, con repositorios falsos.
/// </summary>
public class DespensaItemAppServiceTests
{
    private readonly IRepository<DespensaItem, Guid> _itemRepository =
        Substitute.For<IRepository<DespensaItem, Guid>>();

    private readonly IRepository<Producto, Guid> _productoRepository =
        Substitute.For<IRepository<Producto, Guid>>();

    private readonly IRepository<AdvertenciaVencimiento, Guid> _advertenciaRepository =
        Substitute.For<IRepository<AdvertenciaVencimiento, Guid>>();

    private readonly IRepository<PreferenciaAlimentaria, Guid> _preferenciasRepository =
        Substitute.For<IRepository<PreferenciaAlimentaria, Guid>>();

    private readonly IAsyncQueryableExecuter _ejecutor = PruebasUnitariasHelper.CrearEjecutor();
    private readonly Guid _usuarioId = Guid.NewGuid();
    private readonly List<DespensaItem> _items = [];
    private readonly List<Producto> _productos = [];
    private readonly List<AdvertenciaVencimiento> _advertencias = [];
    private readonly List<PreferenciaAlimentaria> _preferencias = [];
    private readonly DespensaItemAppService _appService;

    public DespensaItemAppServiceTests()
    {
        _itemRepository.GetQueryableAsync().Returns(_ => Task.FromResult(_items.AsQueryable()));
        _itemRepository.AsyncExecuter.Returns(_ejecutor);
        _itemRepository
            .FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(_items.FirstOrDefault(x => x.Id == ci.Arg<Guid>())));
        _itemRepository
            .InsertAsync(Arg.Any<DespensaItem>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _items.Add(ci.Arg<DespensaItem>());
                return Task.FromResult(ci.Arg<DespensaItem>());
            });
        _itemRepository
            .UpdateAsync(Arg.Any<DespensaItem>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(ci.Arg<DespensaItem>()));
        _itemRepository
            .DeleteAsync(Arg.Any<DespensaItem>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        _productoRepository.GetQueryableAsync().Returns(_ => Task.FromResult(_productos.AsQueryable()));
        _productoRepository
            .GetListAsync(Arg.Any<Expression<Func<Producto, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var predicado = ci.Arg<Expression<Func<Producto, bool>>>().Compile();
                return Task.FromResult(_productos.Where(predicado).ToList());
            });
        _productoRepository
            .GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var id = ci.Arg<Guid>();
                var producto = _productos.FirstOrDefault(x => x.Id == id)
                    ?? throw new EntityNotFoundException(typeof(Producto), id);
                return Task.FromResult(producto);
            });
        _productoRepository
            .FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(_productos.FirstOrDefault(x => x.Id == ci.Arg<Guid>())));

        _advertenciaRepository.GetQueryableAsync().Returns(_ => Task.FromResult(_advertencias.AsQueryable()));
        _advertenciaRepository.AsyncExecuter.Returns(_ejecutor);
        _advertenciaRepository
            .DeleteAsync(Arg.Any<Expression<Func<AdvertenciaVencimiento, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        _preferenciasRepository.GetQueryableAsync()
            .Returns(_ => Task.FromResult(_preferencias.AsQueryable()));
        _preferenciasRepository.AsyncExecuter.Returns(_ejecutor);

        _appService = new DespensaItemAppService(
            _itemRepository,
            _productoRepository,
            _advertenciaRepository,
            _preferenciasRepository);

        PruebasUnitariasHelper.ConfigurarAppService(
            _appService,
            PruebasUnitariasHelper.CrearUsuario(_usuarioId),
            _ejecutor);
    }

    [Fact]
    public async Task Deberia_Listar_Solo_Los_Items_Propios_Con_Nombre_Y_Vencimiento()
    {
        var producto = CrearProducto("Leche");
        var propio = CrearItem(_usuarioId, producto.Id, DateTime.UtcNow.Date.AddDays(2));
        CrearItem(Guid.NewGuid(), producto.Id, null);

        var resultado = await _appService.GetListAsync(new PagedResultRequestDto());

        resultado.TotalCount.ShouldBe(1);
        var dto = resultado.Items.Single();
        dto.Id.ShouldBe(propio.Id);
        dto.NombreProducto.ShouldBe("Leche");
        dto.EstadoVencimiento.ShouldBe(EstadoVencimientoItem.ProximoAVencer);
        dto.DiasParaVencer.ShouldBe(2);
    }

    [Fact]
    public async Task Deberia_Devolver_Nombre_Nulo_Si_El_Producto_No_Existe()
    {
        var item = CrearItem(_usuarioId, Guid.NewGuid(), null);

        var resultado = await _appService.GetListAsync(new PagedResultRequestDto());

        var dto = resultado.Items.Single();
        dto.Id.ShouldBe(item.Id);
        dto.NombreProducto.ShouldBeNull();
        dto.EstadoVencimiento.ShouldBe(EstadoVencimientoItem.SinFecha);
    }

    [Fact]
    public async Task Deberia_Incluir_La_Advertencia_Activa_Y_La_Evaluacion_De_Preferencias()
    {
        var producto = CrearProducto("Galletitas", alergenos: "milk", ingredientes: "harina, azúcar");
        var item = CrearItem(_usuarioId, producto.Id, null);
        _advertencias.Add(new AdvertenciaVencimiento
        {
            DespensaItemId = item.Id,
            Activa = true,
            Mensaje = "Advertencia vigente"
        });

        var preferencias = new PreferenciaAlimentaria(Guid.NewGuid(), _usuarioId);
        preferencias.Actualizar(["leche"], [], true, 3);
        _preferencias.Add(preferencias);

        var resultado = await _appService.GetListAsync(new PagedResultRequestDto());

        var dto = resultado.Items.Single();
        dto.AdvertenciaVencimiento.ShouldBe("Advertencia vigente");
        dto.EstadoPreferencias.ShouldBe(EstadoEvaluacionPreferencias.Coincidencia);
        dto.CoincidenciasPreferencias.ShouldContain("leche");
        dto.MostrarAlertasPreferencias.ShouldBeTrue();
    }

    [Fact]
    public async Task Deberia_No_Evaluar_Preferencias_Si_El_Usuario_No_Configuro_Ninguna()
    {
        var producto = CrearProducto("Galletitas", alergenos: "milk", ingredientes: "harina");
        CrearItem(_usuarioId, producto.Id, null);

        var resultado = await _appService.GetListAsync(new PagedResultRequestDto());

        var dto = resultado.Items.Single();
        dto.EstadoPreferencias.ShouldBeNull();
        dto.CoincidenciasPreferencias.ShouldBeEmpty();
    }

    [Fact]
    public async Task Deberia_Crear_Un_Item_Con_El_Usuario_Actual_Como_Propietario()
    {
        var producto = CrearProducto("Yerba");

        var resultado = await _appService.CreateAsync(new CreateDespensaItemDto
        {
            ProductoId = producto.Id,
            Cantidad = 2,
            Unidad = "  kg  ",
            FechaVencimiento = DateTime.UtcNow.Date.AddDays(1)
        });

        resultado.ProductoId.ShouldBe(producto.Id);
        resultado.NombreProducto.ShouldBe("Yerba");
        resultado.Cantidad.ShouldBe(2);
        resultado.Unidad.ShouldBe("kg");
        resultado.Estado.ShouldBe(EstadoItemDespensa.Disponible);
        _items.Single().PropietarioId.ShouldBe(_usuarioId);
    }

    [Fact]
    public async Task Deberia_Fallar_Al_Crear_Un_Item_Con_Producto_Inexistente()
    {
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            _appService.CreateAsync(new CreateDespensaItemDto { ProductoId = Guid.NewGuid() }));
    }

    [Fact]
    public async Task Deberia_Actualizar_Un_Item_Propio()
    {
        var producto = CrearProducto("Fideos");
        var item = CrearItem(_usuarioId, producto.Id, null);

        var resultado = await _appService.UpdateAsync(item.Id, new UpdateDespensaItemDto
        {
            Cantidad = 3.5m,
            Unidad = " paquete ",
            FechaVencimiento = DateTime.UtcNow.Date
        });

        resultado.Cantidad.ShouldBe(3.5m);
        resultado.Unidad.ShouldBe("paquete");
        resultado.EstadoVencimiento.ShouldBe(EstadoVencimientoItem.VenceHoy);
        item.Unidad.ShouldBe("paquete");
    }

    [Fact]
    public async Task Deberia_Rechazar_La_Modificacion_De_Un_Item_Ajeno()
    {
        var item = CrearItem(Guid.NewGuid(), Guid.NewGuid(), null);

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            _appService.UpdateAsync(item.Id, new UpdateDespensaItemDto { Cantidad = 10 }));
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            _appService.MarcarConsumidoAsync(item.Id));
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            _appService.ActualizarNotaAsync(item.Id, new ActualizarNotaDespensaItemDto { Nota = "x" }));
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            _appService.DeleteAsync(item.Id));

        item.Cantidad.ShouldBeNull();
        item.Estado.ShouldBe(EstadoItemDespensa.Disponible);
    }

    [Fact]
    public async Task Deberia_Marcar_Consumido_Un_Item_Propio()
    {
        var item = CrearItem(_usuarioId, Guid.NewGuid(), null);

        var resultado = await _appService.MarcarConsumidoAsync(item.Id);

        resultado.Estado.ShouldBe(EstadoItemDespensa.Consumido);
    }

    [Fact]
    public async Task Deberia_Guardar_Una_Nota_Privada_Normalizada()
    {
        var item = CrearItem(_usuarioId, Guid.NewGuid(), null);

        var resultado = await _appService.ActualizarNotaAsync(item.Id, new ActualizarNotaDespensaItemDto
        {
            Nota = "  abrir antes de usar  "
        });

        resultado.Nota.ShouldBe("abrir antes de usar");
        item.Nota.ShouldBe("abrir antes de usar");
    }

    [Fact]
    public async Task Deberia_Eliminar_El_Item_Y_Su_Advertencia()
    {
        var item = CrearItem(_usuarioId, Guid.NewGuid(), null);

        await _appService.DeleteAsync(item.Id);

        await _advertenciaRepository.Received(1).DeleteAsync(
            Arg.Any<Expression<Func<AdvertenciaVencimiento, bool>>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
        await _itemRepository.Received(1).DeleteAsync(
            item,
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Deberia_Aplicar_La_Evaluacion_Al_Crear_Con_Preferencias()
    {
        var producto = CrearProducto("Salsa", alergenos: "soy", ingredientes: "agua, sal");
        var preferencias = new PreferenciaAlimentaria(Guid.NewGuid(), _usuarioId);
        preferencias.Actualizar(["soja"], [], false, 3);
        _preferencias.Add(preferencias);

        var resultado = await _appService.CreateAsync(new CreateDespensaItemDto { ProductoId = producto.Id });

        resultado.EstadoPreferencias.ShouldBe(EstadoEvaluacionPreferencias.Coincidencia);
        resultado.CoincidenciasPreferencias.ShouldContain("soja");
        resultado.MostrarAlertasPreferencias.ShouldBeFalse();
    }

    private Producto CrearProducto(string nombre, string? alergenos = null, string? ingredientes = null)
    {
        var producto = new Producto(Guid.NewGuid(), nombre);
        if (alergenos != null || ingredientes != null)
        {
            producto.ActualizarDatosManuales(nombre, null, null, ingredientes, alergenos, null, null);
        }

        _productos.Add(producto);
        return producto;
    }

    private DespensaItem CrearItem(Guid propietarioId, Guid productoId, DateTime? fechaVencimiento)
    {
        var item = new DespensaItem(Guid.NewGuid(), propietarioId, productoId, null, null, fechaVencimiento);
        _items.Add(item);
        return item;
    }
}
