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

    // RF-12: evaluación de los datos disponibles de un producto externo antes de guardarlo.
    Task<EvaluacionProductoDto> EvaluarProductoExternoAsync(EvaluarProductoExternoDto input);
}
