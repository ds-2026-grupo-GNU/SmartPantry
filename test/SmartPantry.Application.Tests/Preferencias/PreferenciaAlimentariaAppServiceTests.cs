using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SmartPantry.Application.Tests.TestSupport;
using SmartPantry.Productos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Xunit;

namespace SmartPantry.Preferencias;

/// <summary>
/// Pruebas unitarias del caso de uso de preferencias: repositorios falsos, sin base de datos.
/// </summary>
public class PreferenciaAlimentariaAppServiceTests
{
    private readonly IRepository<PreferenciaAlimentaria, Guid> _preferenciasRepository =
        Substitute.For<IRepository<PreferenciaAlimentaria, Guid>>();

    private readonly IRepository<Producto, Guid> _productosRepository =
        Substitute.For<IRepository<Producto, Guid>>();

    private readonly IAsyncQueryableExecuter _ejecutor = PruebasUnitariasHelper.CrearEjecutor();
    private readonly Guid _usuarioId = Guid.NewGuid();
    private readonly List<PreferenciaAlimentaria> _preferencias = [];
    private readonly PreferenciaAlimentariaAppService _appService;

    public PreferenciaAlimentariaAppServiceTests()
    {
        _preferenciasRepository.GetQueryableAsync()
            .Returns(_ => Task.FromResult(_preferencias.AsQueryable()));
        _preferenciasRepository.AsyncExecuter.Returns(_ejecutor);
        _preferenciasRepository
            .InsertAsync(Arg.Any<PreferenciaAlimentaria>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _preferencias.Add(ci.Arg<PreferenciaAlimentaria>());
                return Task.FromResult(ci.Arg<PreferenciaAlimentaria>());
            });
        _preferenciasRepository
            .UpdateAsync(Arg.Any<PreferenciaAlimentaria>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(ci.Arg<PreferenciaAlimentaria>()));

        _appService = new PreferenciaAlimentariaAppService(_preferenciasRepository, _productosRepository);
        PruebasUnitariasHelper.ConfigurarAppService(
            _appService,
            PruebasUnitariasHelper.CrearUsuario(_usuarioId),
            _ejecutor);
    }

    [Fact]
    public async Task Deberia_Devolver_Valores_Por_Defecto_Cuando_No_Hay_Preferencias()
    {
        var resultado = await _appService.GetAsync();

        resultado.Alergenos.ShouldBeEmpty();
        resultado.Ingredientes.ShouldBeEmpty();
        resultado.MostrarAlertas.ShouldBeTrue();
        resultado.DiasUmbralVencimiento.ShouldBe(PreferenciaAlimentariaConsts.DiasUmbralVencimientoPorDefecto);
        resultado.TienePreferencias.ShouldBeFalse();
    }

    [Fact]
    public async Task Deberia_Insertar_Preferencias_Si_El_Usuario_No_Tiene()
    {
        var resultado = await _appService.UpdateAsync(new ActualizarPreferenciaAlimentariaDto
        {
            Alergenos = ["  leche  ", "LECHE", "maní"],
            Ingredientes = ["sal"],
            MostrarAlertas = false,
            DiasUmbralVencimiento = 10
        });

        resultado.Alergenos.ShouldBe(["leche", "maní"]);
        resultado.Ingredientes.ShouldBe(["sal"]);
        resultado.MostrarAlertas.ShouldBeFalse();
        resultado.DiasUmbralVencimiento.ShouldBe(10);
        resultado.TienePreferencias.ShouldBeTrue();
        _preferencias.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Deberia_Actualizar_Las_Preferencias_Existentes()
    {
        var existente = new PreferenciaAlimentaria(Guid.NewGuid(), _usuarioId);
        existente.Actualizar(["maní"], [], true, 3);
        _preferencias.Add(existente);

        var resultado = await _appService.UpdateAsync(new ActualizarPreferenciaAlimentariaDto
        {
            Alergenos = ["leche"],
            Ingredientes = ["azúcar"],
            MostrarAlertas = true,
            DiasUmbralVencimiento = 5
        });

        resultado.Alergenos.ShouldBe(["leche"]);
        resultado.Ingredientes.ShouldBe(["azúcar"]);
        resultado.DiasUmbralVencimiento.ShouldBe(5);
        _preferencias.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Deberia_Evaluar_Un_Producto_Persistido_Contra_Las_Preferencias()
    {
        var producto = new Producto(Guid.NewGuid(), "Galletitas");
        producto.ActualizarDatosManuales("Galletitas", null, null, "harina, azúcar", "milk, nuts", null, null);
        _productosRepository
            .FindAsync(producto.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Producto?>(producto));

        var preferencias = new PreferenciaAlimentaria(Guid.NewGuid(), _usuarioId);
        preferencias.Actualizar(["leche"], [], true, 3);
        _preferencias.Add(preferencias);

        var resultado = await _appService.EvaluarProductoAsync(producto.Id);

        resultado.ProductoId.ShouldBe(producto.Id);
        resultado.Estado.ShouldBe(EstadoEvaluacionPreferencias.Coincidencia);
        resultado.Coincidencias.ShouldContain("leche");
        resultado.MostrarAlertas.ShouldBeTrue();
    }

    [Fact]
    public async Task Deberia_Fallar_Al_Evaluar_Un_Producto_Inexistente()
    {
        _productosRepository
            .FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Producto?>(null));

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            _appService.EvaluarProductoAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Deberia_Evaluar_Los_Datos_Externos_Antes_De_Guardarlos()
    {
        var preferencias = new PreferenciaAlimentaria(Guid.NewGuid(), _usuarioId);
        preferencias.Actualizar(["leche"], ["sal"], true, 3);
        _preferencias.Add(preferencias);

        var resultado = await _appService.EvaluarProductoExternoAsync(new EvaluarProductoExternoDto
        {
            Alergenos = "milk",
            Ingredientes = "agua, sal"
        });

        resultado.ProductoId.ShouldBe(Guid.Empty);
        resultado.Estado.ShouldBe(EstadoEvaluacionPreferencias.Coincidencia);
        resultado.Coincidencias.ShouldContain("leche");
        resultado.Coincidencias.ShouldContain("sal");
        resultado.MostrarAlertas.ShouldBeTrue();
    }

    [Fact]
    public async Task Deberia_Informar_No_Verificable_Si_Faltan_Datos_Externos()
    {
        var preferencias = new PreferenciaAlimentaria(Guid.NewGuid(), _usuarioId);
        preferencias.Actualizar(["leche"], [], true, 3);
        _preferencias.Add(preferencias);

        var resultado = await _appService.EvaluarProductoExternoAsync(new EvaluarProductoExternoDto());

        resultado.Estado.ShouldBe(EstadoEvaluacionPreferencias.NoVerificable);
    }

    [Fact]
    public async Task Deberia_Mostrar_Alertas_Por_Defecto_Sin_Preferencias()
    {
        var resultado = await _appService.EvaluarProductoExternoAsync(new EvaluarProductoExternoDto
        {
            Alergenos = "milk",
            Ingredientes = "sal"
        });

        resultado.Estado.ShouldBe(EstadoEvaluacionPreferencias.SinPreferencias);
        resultado.MostrarAlertas.ShouldBeTrue();
    }
}
