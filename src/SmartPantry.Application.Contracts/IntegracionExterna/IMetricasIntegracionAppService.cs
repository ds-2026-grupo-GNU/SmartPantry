using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.IntegracionExterna;

public interface IMetricasIntegracionAppService : IApplicationService
{
    Task<MetricasIntegracionDto> GetAsync(MetricasIntegracionInputDto input);
}
