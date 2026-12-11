using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SmartPantry.Application.Tests.TestSupport;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.ObjectMapping;
using Xunit;

namespace SmartPantry.Productos;

/// <summary>
/// Pruebas unitarias del AppService de productos: alta manual, corrección y
/// guardado desde el catálogo externo sin duplicar el código de barras (RF-08).
/// </summary>
public class ProductoAppServiceTests
{
    private readonly IRepository<Producto, Guid> _repository = Substitute.For<IRepository<Producto, Guid>>();
    private readonly IAsyncQueryableExecuter _ejecutor = PruebasUnitariasHelper.CrearEjecutor();
    private readonly List<Producto> _productos = [];
    private readonly ProductoAppService _appService;

    public ProductoAppServiceTests()
    {
        _repository.GetQueryableAsync().Returns(_ => Task.FromResult(_productos.AsQueryable()));
        _repository.AsyncExecuter.Returns(_ejecutor);
        _repository
            .InsertAsync(Arg.Any<Producto>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _productos.Add(ci.Arg<Producto>());
                return Task.FromResult(ci.Arg<Producto>());
            });
        _repository
            .UpdateAsync(Arg.Any<Producto>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(ci.Arg<Producto>()));

        var mapper = Substitute.For<IObjectMapper>();
        mapper.Map<Producto, ProductoDto>(Arg.Any<Producto>())
            .Returns(ci =>
            {
                var producto = ci.Arg<Producto>();
                return new ProductoDto
                {
                    Id = producto.Id,
                    Nombre = producto.Nombre,
                    CodigoBarras = producto.CodigoBarras,
                    Marca = producto.Marca,
                    ImagenUrl = producto.ImagenUrl,
                    Categorias = producto.Categorias,
                    Ingredientes = producto.Ingredientes,
                    Alergenos = producto.Alergenos,
                    NutriScore = producto.NutriScore,
                    Nova = producto.Nova,
                    FuenteDatos = producto.FuenteDatos,
                    FechaConsulta = producto.FechaConsulta
                };
            });

        _appService = new ProductoAppService(_repository);
        PruebasUnitariasHelper.ConfigurarAppService(
            _appService,
            PruebasUnitariasHelper.CrearUsuario(Guid.NewGuid()),
            _ejecutor,
            mapper);
    }

    [Fact]
    public async Task Deberia_Crear_Producto_Normalizando_Nombre_Y_Codigo()
    {
        var resultado = await _appService.CreateAsync(new CreateProductoDto
        {
            Nombre = "  Harina 000  ",
            CodigoBarras = "  12345678  ",
            Marca = "Marca",
            Nova = 2
        });

        resultado.Nombre.ShouldBe("Harina 000");
        resultado.CodigoBarras.ShouldBe("12345678");
        resultado.FuenteDatos.ShouldBe(ProductoConsts.FuenteCargaManual);
        resultado.Nova.ShouldBe(2);
        _productos.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Deberia_Crear_Producto_Sin_Codigo_De_Barras()
    {
        var resultado = await _appService.CreateAsync(new CreateProductoDto { Nombre = "Arroz" });

        resultado.CodigoBarras.ShouldBeNull();
        resultado.FuenteDatos.ShouldBeNull();
    }

    [Fact]
    public async Task Deberia_Rechazar_Un_Codigo_De_Barras_Duplicado()
    {
        _productos.Add(new Producto(Guid.NewGuid(), "Existente", "12345678"));

        var excepcion = await Should.ThrowAsync<BusinessException>(() =>
            _appService.CreateAsync(new CreateProductoDto
            {
                Nombre = "Duplicado",
                CodigoBarras = " 12345678 "
            }));

        excepcion.Code.ShouldBe(SmartPantryDomainErrorCodes.CodigoBarrasDuplicado);
        _productos.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Deberia_Actualizar_Solo_Los_Datos_Descriptivos()
    {
        var producto = new Producto(Guid.NewGuid(), "Original", "12345678");
        _productos.Add(producto);
        _repository
            .GetAsync(producto.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(producto));

        var resultado = await _appService.UpdateAsync(producto.Id, new UpdateProductoDto
        {
            Nombre = "Corregido",
            Marca = "Marca",
            Ingredientes = "agua, sal",
            NutriScore = "A",
            Nova = 1
        });

        resultado.Nombre.ShouldBe("Corregido");
        resultado.Marca.ShouldBe("Marca");
        resultado.Ingredientes.ShouldBe("agua, sal");
        resultado.NutriScore.ShouldBe("a");
        resultado.Nova.ShouldBe(1);
        resultado.CodigoBarras.ShouldBe("12345678");
    }

    [Fact]
    public async Task Deberia_Guardar_Un_Producto_Externo_Nuevo()
    {
        var resultado = await _appService.GuardarDesdeExternoAsync(new GuardarProductoExternoDto
        {
            CodigoBarras = "3017620422003",
            Nombre = "Nutella",
            Marca = "Ferrero",
            Ingredientes = "azúcar, aceite",
            Alergenos = "milk, nuts",
            NutriScore = "E",
            Nova = 4
        });

        resultado.CodigoBarras.ShouldBe("3017620422003");
        resultado.Nombre.ShouldBe("Nutella");
        resultado.FuenteDatos.ShouldBe(ProductoConsts.FuenteOpenFoodFacts);
        resultado.FechaConsulta.ShouldNotBeNull();
        _productos.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Deberia_Guardar_Externo_Con_NutriScore_Desconocido_Como_No_Informado()
    {
        // Open Food Facts informa "unknown" cuando no calculó el grado: no debe
        // rechazar el guardado ni persistirse como si fuera un grado válido.
        var resultado = await _appService.GuardarDesdeExternoAsync(new GuardarProductoExternoDto
        {
            CodigoBarras = "3017620422003",
            Nombre = "Producto sin grado",
            NutriScore = "unknown"
        });

        resultado.NutriScore.ShouldBeNull();
        _productos.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Deberia_Actualizar_En_Lugar_De_Duplicar_Al_Guardar_Externo()
    {
        var existente = new Producto(Guid.NewGuid(), "Nutella vieja", "3017620422003");
        _productos.Add(existente);

        var resultado = await _appService.GuardarDesdeExternoAsync(new GuardarProductoExternoDto
        {
            CodigoBarras = "3017620422003",
            Nombre = "Nutella nueva",
            Marca = "Ferrero"
        });

        resultado.Id.ShouldBe(existente.Id);
        resultado.Nombre.ShouldBe("Nutella nueva");
        _productos.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Deberia_Requerir_Codigo_Al_Guardar_Desde_Externo()
    {
        var excepcion = await Should.ThrowAsync<BusinessException>(() =>
            _appService.GuardarDesdeExternoAsync(new GuardarProductoExternoDto
            {
                CodigoBarras = "   ",
                Nombre = "Sin código"
            }));

        excepcion.Code.ShouldBe(SmartPantryDomainErrorCodes.CodigoBarrasRequerido);
        _productos.ShouldBeEmpty();
    }
}
