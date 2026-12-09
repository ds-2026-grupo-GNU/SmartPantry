using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SmartPantry.Productos;

/// <summary>
/// Contrato del catálogo propio. Incluye el CRUD de TP05/TP06 y el guardado de un
/// producto ya consultado en el catálogo externo (RF-08).
/// </summary>
public interface IProductoAppService :
    ICrudAppService<
        ProductoDto,
        Guid,
        PagedAndSortedResultRequestDto,
        CreateProductoDto,
        UpdateProductoDto>
{
    Task<ProductoDto> GuardarDesdeExternoAsync(GuardarProductoExternoDto input);
}
