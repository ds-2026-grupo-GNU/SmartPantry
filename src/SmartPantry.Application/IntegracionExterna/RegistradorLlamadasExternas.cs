using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace SmartPantry.IntegracionExterna;

public class RegistradorLlamadasExternas : IRegistradorLlamadasExternas, ITransientDependency
{
    private readonly IRepository<RegistroLlamadaExterna, Guid> _repository;
    private readonly ILogger<RegistradorLlamadasExternas> _logger;

    public RegistradorLlamadasExternas(
        IRepository<RegistroLlamadaExterna, Guid> repository,
        ILogger<RegistradorLlamadasExternas> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task RegistrarAsync(
        TipoLlamadaExterna tipo,
        ResultadoLlamadaExterna resultado,
        int duracionMs,
        string? operacion)
    {
        try
        {
            await _repository.InsertAsync(new RegistroLlamadaExterna(
                Guid.NewGuid(),
                tipo,
                resultado,
                duracionMs,
                operacion,
                DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            // Nunca se pierde la operación principal por una métrica.
            _logger.LogWarning(ex, "No se pudo registrar la métrica de la llamada externa {Operacion}", operacion);
        }
    }
}
