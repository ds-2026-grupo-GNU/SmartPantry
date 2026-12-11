using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.Seguridad;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace SmartPantry.Productos;

[Authorize(UsuarioAutenticadoRequirement.PolicyName)]
public class ProductoAppService :
    CrudAppService<
        Producto,
        ProductoDto,
        Guid,
        PagedAndSortedResultRequestDto,
        CreateProductoDto,
        UpdateProductoDto>,
    IProductoAppService
{
    public ProductoAppService(IRepository<Producto, Guid> repository)
        : base(repository)
    {
    }

    public override async Task<ProductoDto> CreateAsync(CreateProductoDto input)
    {
        var codigoBarras = NormalizarCodigo(input.CodigoBarras);
        await VerificarCodigoDisponibleAsync(codigoBarras);

        var producto = new Producto(GuidGenerator.Create(), input.Nombre, codigoBarras);
        producto.ActualizarDatosManuales(
            input.Nombre,
            input.Marca,
            input.Categorias,
            input.Ingredientes,
            input.Alergenos,
            input.NutriScore,
            input.Nova);

        await Repository.InsertAsync(producto, autoSave: true);

        return ObjectMapper.Map<Producto, ProductoDto>(producto);
    }

    public override async Task<ProductoDto> UpdateAsync(Guid id, UpdateProductoDto input)
    {
        var producto = await Repository.GetAsync(id);

        // El código de barras no se modifica por esta vía.
        producto.ActualizarDatosManuales(
            input.Nombre,
            input.Marca,
            input.Categorias,
            input.Ingredientes,
            input.Alergenos,
            input.NutriScore,
            input.Nova);

        await Repository.UpdateAsync(producto, autoSave: true);

        return ObjectMapper.Map<Producto, ProductoDto>(producto);
    }

    /// <summary>
    /// RF-08: guarda un producto ya consultado en el catálogo externo. Si el código
    /// de barras ya existe, actualiza el producto en lugar de duplicarlo (el índice
    /// único de la base es la última defensa ante una carrera).
    /// </summary>
    public async Task<ProductoDto> GuardarDesdeExternoAsync(GuardarProductoExternoDto input)
    {
        var codigoBarras = NormalizarCodigo(input.CodigoBarras)
            ?? throw new BusinessException(SmartPantryDomainErrorCodes.CodigoBarrasRequerido);

        var existente = await Repository.FirstOrDefaultAsync(x => x.CodigoBarras == codigoBarras);

        Producto producto;
        if (existente == null)
        {
            producto = new Producto(GuidGenerator.Create(), input.Nombre);
        }
        else
        {
            producto = existente;
        }

        producto.ActualizarDesdeExterno(
            codigoBarras,
            input.Nombre,
            input.Marca,
            input.ImagenUrl,
            input.Categorias,
            input.Ingredientes,
            input.Alergenos,
            input.NutriScore,
            input.Nova,
            DateTime.UtcNow);

        if (existente == null)
        {
            await Repository.InsertAsync(producto, autoSave: true);
        }
        else
        {
            await Repository.UpdateAsync(producto, autoSave: true);
        }

        return ObjectMapper.Map<Producto, ProductoDto>(producto);
    }

    private async Task VerificarCodigoDisponibleAsync(string? codigoBarras)
    {
        if (codigoBarras == null)
        {
            return;
        }

        var existente = await Repository.FirstOrDefaultAsync(x => x.CodigoBarras == codigoBarras);
        if (existente != null)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.CodigoBarrasDuplicado)
                .WithData("CodigoBarras", codigoBarras);
        }
    }

    private static string? NormalizarCodigo(string? codigoBarras)
    {
        return string.IsNullOrWhiteSpace(codigoBarras) ? null : codigoBarras.Trim();
    }
}
