using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.CatalogoExterno;

public interface ICatalogoExternoAppService : IApplicationService
{
    // RF-05 / RF-06: consulta por código de barras.
    Task<ProductoExternoDto> GetPorCodigoAsync(ConsultarProductoExternoDto input);

    // RF-06: búsqueda por texto libre paginada.
    Task<ResultadoBusquedaExternaDto> BuscarPorTextoAsync(BuscarProductoExternoDto input);
}
