using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.CatalogoExterno;

public interface ICatalogoExternoAppService : IApplicationService
{
    // RF-05 / RF-06: consulta por código de barras.
    Task<ProductoExternoDto> GetPorCodigoAsync(ConsultarProductoExternoDto input);

    // RF-07: búsqueda por texto libre.
    Task<ResultadoBusquedaExternaDto> BuscarPorTextoAsync(BuscarProductoExternoDto input);
}
