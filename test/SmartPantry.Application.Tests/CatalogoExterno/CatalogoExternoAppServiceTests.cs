using System.Collections.Generic;
using System.Threading.Tasks;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Xunit;
using SmartPantry.CatalogoExterno;
using SmartPantry.IntegracionExterna;

namespace SmartPantry.Application.Tests.CatalogoExterno;

public class CatalogoExternoAppServiceTests
{
    private readonly IExternalProductCatalogClient _mockClient;
    private readonly IExternalProductSearchClient _mockSearchClient;
    private readonly IRegistradorLlamadasExternas _mockRegistrador;
    private readonly CatalogoExternoAppService _appService;

    public CatalogoExternoAppServiceTests()
    {
        // 1. Creamos "dobles" falsos de las interfaces usando NSubstitute
        _mockClient = Substitute.For<IExternalProductCatalogClient>();
        _mockSearchClient = Substitute.For<IExternalProductSearchClient>();
        _mockRegistrador = Substitute.For<IRegistradorLlamadasExternas>();

        // 2. Le inyectamos estos dobles al servicio real
        _appService = new CatalogoExternoAppService(_mockClient, _mockSearchClient, _mockRegistrador);
    }

    [Fact]
    public async Task Deberia_Retornar_Encontrado_Cuando_El_Producto_Existe()
    {
        var codigo = "3017620422003";
        _mockClient.GetByBarcodeAsync(codigo).Returns(new ExternalProductDto
        {
            Nombre = "Nutella",
            Marca = "Ferrero",
            ImagenUrl = "http://ejemplo.com/nutella.jpg"
        });

        var input = new ConsultarProductoExternoDto { CodigoBarras = codigo };

        // Act:Ejecutamos el servicio
        var resultado = await _appService.GetPorCodigoAsync(input);

        // Assert: Comprobamos que el servicio tradujo bien los datos
        resultado.ShouldNotBeNull();
        resultado.Estado.ShouldBe(EstadoConsultaProductoExterno.Encontrado);
        resultado.Nombre.ShouldBe("Nutella");
        resultado.Marca.ShouldBe("Ferrero");
        resultado.ImagenUrl.ShouldBe("http://ejemplo.com/nutella.jpg");
    }

    [Fact]
    public async Task Deberia_Retornar_No_Encontrado_Cuando_El_Producto_No_Existe()
    {
        // Arrange: Simulamos que el mock devuelve null (404 Not Found)
        var codigo = "0000000000000";
        _mockClient.GetByBarcodeAsync(codigo).Returns((ExternalProductDto?)null);

        var input = new ConsultarProductoExternoDto { CodigoBarras = codigo };

        // Act
        var resultado = await _appService.GetPorCodigoAsync(input);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.Estado.ShouldBe(EstadoConsultaProductoExterno.NoEncontrado);
        resultado.Nombre.ShouldBeNull();
    }

    [Fact]
    public async Task Deberia_Manejar_Datos_Ausentes_Correctamente()
    {
        // Arrange: Simulamos un producto que no tiene marca ni imagen (RF-09)
        var codigo = "12345678";
        _mockClient.GetByBarcodeAsync(codigo).Returns(new ExternalProductDto
        {
            Nombre = "Producto Genérico",
            Marca = null,
            ImagenUrl = null
        });

        var input = new ConsultarProductoExternoDto { CodigoBarras = codigo };

        // Act
        var resultado = await _appService.GetPorCodigoAsync(input);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.Estado.ShouldBe(EstadoConsultaProductoExterno.Encontrado);
        resultado.Nombre.ShouldBe("Producto Genérico");
        resultado.Marca.ShouldBeNull(); // No debe inventar datos
        resultado.ImagenUrl.ShouldBeNull();
    }

    [Fact]
    public async Task Deberia_Retornar_Limite_De_Consultas_Cuando_El_Proveedor_Responde_429()
    {
        // Arrange: Simulamos el error 429 Too Many Requests
        var codigo = "11111111";
        _mockClient.GetByBarcodeAsync(codigo).ThrowsAsync(new ProveedorLimiteConsultasException());

        var input = new ConsultarProductoExternoDto { CodigoBarras = codigo };

        // Act: la excepción no debe escapar del servicio
        var resultado = await _appService.GetPorCodigoAsync(input);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.Estado.ShouldBe(EstadoConsultaProductoExterno.LimiteDeConsultas);
        resultado.Nombre.ShouldBeNull();
    }

    [Fact]
    public async Task Deberia_Retornar_Proveedor_No_Disponible_Cuando_El_Proveedor_Falla()
    {
        // Arrange: Simulamos un error de red, timeout o HTTP 500
        var codigo = "99999999";
        _mockClient.GetByBarcodeAsync(codigo).ThrowsAsync(new ProveedorNoDisponibleException("El catálogo externo de productos no está disponible."));

        var input = new ConsultarProductoExternoDto { CodigoBarras = codigo };

        // Act: la excepción no debe escapar del servicio
        var resultado = await _appService.GetPorCodigoAsync(input);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.Estado.ShouldBe(EstadoConsultaProductoExterno.ProveedorNoDisponible);
        resultado.Nombre.ShouldBeNull();
    }

    [Fact]
    public async Task Deberia_Buscar_Por_Texto_Y_Traducir_Los_Resultados()
    {
        _mockSearchClient.SearchAsync("leche", 1, 10).Returns(new ExternalProductSearchResult
        {
            Productos =
            [
                new()
                {
                    CodigoBarras = "8412345678901",
                    Nombre = "Leche entera",
                    Marca = "Marca"
                }
            ],
            Total = 42
        });

        var resultado = await _appService.BuscarPorTextoAsync(new BuscarProductoExternoDto
        {
            Consulta = "  leche  ",
            MaxResultados = 10
        });

        resultado.Estado.ShouldBe(EstadoConsultaProductoExterno.Encontrado);
        resultado.Consulta.ShouldBe("leche");
        resultado.Productos.Count.ShouldBe(1);
        resultado.Productos[0].Nombre.ShouldBe("Leche entera");
        resultado.Productos[0].CodigoBarras.ShouldBe("8412345678901");
        // RF-06: la paginación viaja en el contrato propio.
        resultado.Total.ShouldBe(42);
        resultado.Pagina.ShouldBe(1);
        resultado.TamanoPagina.ShouldBe(10);
    }

    [Fact]
    public async Task Deberia_Propagar_La_Pagina_Solicitada_Al_Proveedor()
    {
        _mockSearchClient.SearchAsync("leche", 3, 5).Returns(new ExternalProductSearchResult
        {
            Productos = [new() { Nombre = "Leche descremada", CodigoBarras = "123" }],
            Total = 12
        });

        var resultado = await _appService.BuscarPorTextoAsync(new BuscarProductoExternoDto
        {
            Consulta = "leche",
            MaxResultados = 5,
            Pagina = 3
        });

        await _mockSearchClient.Received(1).SearchAsync("leche", 3, 5);
        resultado.Pagina.ShouldBe(3);
        resultado.TamanoPagina.ShouldBe(5);
        resultado.Total.ShouldBe(12);
    }

    [Fact]
    public async Task Deberia_Informar_No_Encontrado_Si_La_Busqueda_No_Tiene_Resultados()
    {
        _mockSearchClient.SearchAsync("zzzz", 1, 10).Returns(new ExternalProductSearchResult
        {
            Productos = [],
            Total = 0
        });

        var resultado = await _appService.BuscarPorTextoAsync(new BuscarProductoExternoDto
        {
            Consulta = "zzzz"
        });

        resultado.Estado.ShouldBe(EstadoConsultaProductoExterno.NoEncontrado);
        resultado.Productos.ShouldBeEmpty();
        resultado.Total.ShouldBe(0);
    }

    [Fact]
    public async Task Deberia_Informar_Limite_De_Consultas_En_La_Busqueda_Por_Texto()
    {
        _mockSearchClient.SearchAsync("leche", 1, 10)
            .ThrowsAsync(new ProveedorLimiteConsultasException());

        var resultado = await _appService.BuscarPorTextoAsync(new BuscarProductoExternoDto
        {
            Consulta = "leche"
        });

        resultado.Estado.ShouldBe(EstadoConsultaProductoExterno.LimiteDeConsultas);
        resultado.Productos.ShouldBeEmpty();
    }

    [Fact]
    public async Task Deberia_Tratar_NutriScore_Desconocido_Como_No_Informado()
    {
        var codigo = "12345678";
        _mockClient.GetByBarcodeAsync(codigo).Returns(new ExternalProductDto
        {
            Nombre = "Producto sin grado",
            NutriScore = "unknown"
        });

        var resultado = await _appService.GetPorCodigoAsync(
            new ConsultarProductoExternoDto { CodigoBarras = codigo });

        resultado.Estado.ShouldBe(EstadoConsultaProductoExterno.Encontrado);
        resultado.NutriScore.ShouldBeNull();
    }
}
