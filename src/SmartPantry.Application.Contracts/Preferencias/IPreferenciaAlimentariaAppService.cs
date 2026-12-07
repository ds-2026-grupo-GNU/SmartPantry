using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.Preferencias;

public interface IPreferenciaAlimentariaAppService : IApplicationService
{
    Task<PreferenciaAlimentariaDto> GetAsync();

    Task<PreferenciaAlimentariaDto> UpdateAsync(ActualizarPreferenciaAlimentariaDto input);

    // RF-12: evaluación reutilizable e informativa de un producto guardado.
    Task<EvaluacionProductoDto> EvaluarProductoAsync(Guid productoId);
}
