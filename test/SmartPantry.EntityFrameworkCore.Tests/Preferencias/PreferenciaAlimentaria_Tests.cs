using System;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.EntityFrameworkCore;
using SmartPantry.Preferencias;
using SmartPantry.Productos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;
using Xunit;

namespace SmartPantry.Preferencias;

public class PreferenciaAlimentaria_Tests : SmartPantryEntityFrameworkCoreTestBase
{
    private readonly IPreferenciaAlimentariaAppService _appService;
    private readonly IRepository<Producto, Guid> _productos;
    private readonly IRepository<PreferenciaAlimentaria, Guid> _preferencias;
    private readonly ICurrentUser _currentUser;

    public PreferenciaAlimentaria_Tests()
    {
        _appService = GetRequiredService<IPreferenciaAlimentariaAppService>();
        _productos = GetRequiredService<IRepository<Producto, Guid>>();
        _preferencias = GetRequiredService<IRepository<PreferenciaAlimentaria, Guid>>();
        _currentUser = GetRequiredService<ICurrentUser>();
    }

    [Fact]
    public async Task Deberia_Devolver_Preferencias_Por_Defecto_Si_No_Configuro_Nada()
    {
        await LimpiarPreferenciasAsync();

        var preferencias = await _appService.GetAsync();

        preferencias.Alergenos.ShouldBeEmpty();
        preferencias.Ingredientes.ShouldBeEmpty();
        preferencias.MostrarAlertas.ShouldBeTrue();
        preferencias.DiasUmbralVencimiento.ShouldBe(
            PreferenciaAlimentariaConsts.DiasUmbralVencimientoPorDefecto);
        preferencias.TienePreferencias.ShouldBeFalse();
    }

    [Fact]
    public async Task Deberia_Guardar_Y_Recuperar_Preferencias()
    {
        var guardadas = await _appService.UpdateAsync(new ActualizarPreferenciaAlimentariaDto
        {
            Alergenos = ["leche", "frutos secos"],
            Ingredientes = ["azúcar"],
            MostrarAlertas = false,
            DiasUmbralVencimiento = 7
        });

        guardadas.Alergenos.ShouldContain("leche");
        guardadas.Alergenos.ShouldContain("frutos secos");
        guardadas.Ingredientes.ShouldContain("azúcar");
        guardadas.MostrarAlertas.ShouldBeFalse();
        guardadas.DiasUmbralVencimiento.ShouldBe(7);

        var recuperadas = await _appService.GetAsync();
        recuperadas.DiasUmbralVencimiento.ShouldBe(7);
        recuperadas.MostrarAlertas.ShouldBeFalse();
    }

    [Fact]
    public async Task Deberia_Informar_Sin_Preferencias_Cuando_No_Configuro_Nada()
    {
        await LimpiarPreferenciasAsync();

        var productoId = await CrearProductoAsync("milk", "azúcar");

        var evaluacion = await _appService.EvaluarProductoAsync(productoId);

        evaluacion.Estado.ShouldBe(EstadoEvaluacionPreferencias.SinPreferencias);
    }

    [Fact]
    public async Task Deberia_Detectar_Coincidencia_Con_Alergeno_En_Ingles()
    {
        await _appService.UpdateAsync(new ActualizarPreferenciaAlimentariaDto
        {
            Alergenos = ["leche"],
            Ingredientes = [],
            DiasUmbralVencimiento = 3
        });

        // El proveedor informa "milk" en inglés; la regla debe reconocer "leche".
        var productoId = await CrearProductoAsync("milk, nuts", "azúcar, aceite de palma");

        var evaluacion = await _appService.EvaluarProductoAsync(productoId);

        evaluacion.Estado.ShouldBe(EstadoEvaluacionPreferencias.Coincidencia);
        evaluacion.Coincidencias.ShouldContain("leche");
    }

    [Fact]
    public async Task Deberia_Informar_Sin_Coincidencias_Si_Hay_Datos_Completos()
    {
        await _appService.UpdateAsync(new ActualizarPreferenciaAlimentariaDto
        {
            Alergenos = ["leche"],
            Ingredientes = [],
            DiasUmbralVencimiento = 3
        });

        var productoId = await CrearProductoAsync("soja", "arroz, agua");

        var evaluacion = await _appService.EvaluarProductoAsync(productoId);

        evaluacion.Estado.ShouldBe(EstadoEvaluacionPreferencias.SinCoincidencias);
    }

    [Fact]
    public async Task Deberia_Informar_No_Verificable_Si_Faltan_Datos()
    {
        await _appService.UpdateAsync(new ActualizarPreferenciaAlimentariaDto
        {
            Alergenos = ["leche"],
            Ingredientes = [],
            DiasUmbralVencimiento = 3
        });

        var productoId = await CrearProductoAsync(null, null);

        var evaluacion = await _appService.EvaluarProductoAsync(productoId);

        // Falta información: nunca se informa "sin riesgo".
        evaluacion.Estado.ShouldBe(EstadoEvaluacionPreferencias.NoVerificable);
    }

    [Fact]
    public async Task Deberia_Evaluar_Producto_Externo_Sin_Guardarlo()
    {
        await _appService.UpdateAsync(new ActualizarPreferenciaAlimentariaDto
        {
            Alergenos = ["leche"],
            Ingredientes = [],
            DiasUmbralVencimiento = 3
        });

        // RF-12: el detalle de un producto externo puede evaluarse antes de guardarlo.
        var evaluacion = await _appService.EvaluarProductoExternoAsync(new EvaluarProductoExternoDto
        {
            Alergenos = "milk, nuts",
            Ingredientes = "azúcar, aceite de palma"
        });

        evaluacion.Estado.ShouldBe(EstadoEvaluacionPreferencias.Coincidencia);
        evaluacion.Coincidencias.ShouldContain("leche");
        evaluacion.ProductoId.ShouldBe(Guid.Empty);
    }

    [Fact]
    public async Task Deberia_Informar_No_Verificable_En_Producto_Externo_Sin_Datos()
    {
        await _appService.UpdateAsync(new ActualizarPreferenciaAlimentariaDto
        {
            Alergenos = ["leche"],
            Ingredientes = [],
            DiasUmbralVencimiento = 3
        });

        var evaluacion = await _appService.EvaluarProductoExternoAsync(new EvaluarProductoExternoDto());

        evaluacion.Estado.ShouldBe(EstadoEvaluacionPreferencias.NoVerificable);
    }

    private async Task<Guid> CrearProductoAsync(string? alergenos, string? ingredientes)
    {
        var producto = new Producto(Guid.NewGuid(), "Producto de prueba");
        producto.ActualizarDatosManuales("Producto de prueba", null, null, ingredientes, alergenos, null, null);

        await WithUnitOfWorkAsync(() => _productos.InsertAsync(producto, autoSave: true));

        return producto.Id;
    }

    private Task LimpiarPreferenciasAsync()
    {
        return WithUnitOfWorkAsync(() =>
            _preferencias.DeleteAsync(x => x.UsuarioId == _currentUser.GetId()));
    }
}
