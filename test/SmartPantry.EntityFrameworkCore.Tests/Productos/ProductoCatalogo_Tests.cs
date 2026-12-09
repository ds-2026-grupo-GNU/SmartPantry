using System;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Validation;
using Xunit;

namespace SmartPantry.Productos;

public class ProductoCatalogo_Tests : SmartPantryEntityFrameworkCoreTestBase
{
    private readonly IProductoAppService _appService;
    private readonly IRepository<Producto, Guid> _repository;

    public ProductoCatalogo_Tests()
    {
        _appService = GetRequiredService<IProductoAppService>();
        _repository = GetRequiredService<IRepository<Producto, Guid>>();
    }

    [Fact]
    public async Task Deberia_Guardar_Producto_Externo_Con_Todos_Los_Datos()
    {
        var dto = await _appService.GuardarDesdeExternoAsync(new GuardarProductoExternoDto
        {
            CodigoBarras = "3017620422003",
            Nombre = "Nutella",
            Marca = "Ferrero",
            Categorias = "Cremas de cacao",
            Ingredientes = "azúcar, aceite de palma, avellanas",
            Alergenos = "leche, frutos secos, soja",
            NutriScore = "e",
            Nova = 3
        });

        dto.CodigoBarras.ShouldBe("3017620422003");
        dto.Nombre.ShouldBe("Nutella");
        dto.Marca.ShouldBe("Ferrero");
        dto.Alergenos.ShouldContain("leche");
        dto.NutriScore.ShouldBe("e");
        dto.Nova.ShouldBe(3);
        dto.FuenteDatos.ShouldBe(ProductoConsts.FuenteOpenFoodFacts);
        dto.FechaConsulta.ShouldNotBeNull();
    }

    [Fact]
    public async Task Deberia_Actualizar_En_Lugar_De_Duplicar_Por_Codigo_De_Barras()
    {
        var primero = await _appService.GuardarDesdeExternoAsync(new GuardarProductoExternoDto
        {
            CodigoBarras = "8412345678901",
            Nombre = "Yogur natural",
            Marca = "Marca A"
        });

        var segundo = await _appService.GuardarDesdeExternoAsync(new GuardarProductoExternoDto
        {
            CodigoBarras = "8412345678901",
            Nombre = "Yogur natural azucarado",
            Marca = "Marca B"
        });

        segundo.Id.ShouldBe(primero.Id);
        segundo.Nombre.ShouldBe("Yogur natural azucarado");
        segundo.Marca.ShouldBe("Marca B");

        var cantidad = await WithUnitOfWorkAsync(() =>
            _repository.CountAsync(x => x.CodigoBarras == "8412345678901"));
        cantidad.ShouldBe(1);
    }

    [Fact]
    public async Task Deberia_Rechazar_Alta_Manual_Con_Codigo_De_Barras_Duplicado()
    {
        await _appService.CreateAsync(new CreateProductoDto
        {
            Nombre = "Arroz",
            CodigoBarras = "8412345678902"
        });

        await Should.ThrowAsync<Volo.Abp.BusinessException>(() =>
            _appService.CreateAsync(new CreateProductoDto
            {
                Nombre = "Arroz integral",
                CodigoBarras = "8412345678902"
            }));
    }

    [Fact]
    public async Task No_Deberia_Aceptar_Codigo_De_Barras_Con_Formato_Invalido()
    {
        await Should.ThrowAsync<AbpValidationException>(() =>
            _appService.CreateAsync(new CreateProductoDto
            {
                Nombre = "Producto inválido",
                CodigoBarras = "ABC123"
            }));
    }

    [Fact]
    public async Task Deberia_Permitir_Varios_Productos_Sin_Codigo_De_Barras()
    {
        var uno = await _appService.CreateAsync(new CreateProductoDto { Nombre = "Sal fina" });
        var dos = await _appService.CreateAsync(new CreateProductoDto { Nombre = "Sal gruesa" });

        uno.Id.ShouldNotBe(dos.Id);
        uno.CodigoBarras.ShouldBeNull();
    }
}
