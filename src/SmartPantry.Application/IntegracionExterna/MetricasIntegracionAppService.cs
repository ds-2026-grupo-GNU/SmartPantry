using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.Permissions;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace SmartPantry.IntegracionExterna;

[Authorize(SmartPantryPermissions.Metricas.Default)]
public class MetricasIntegracionAppService : SmartPantryAppService, IMetricasIntegracionAppService
{
    private const int DiasPorDefecto = 30;

    private readonly IRepository<RegistroLlamadaExterna, Guid> _repository;

    public MetricasIntegracionAppService(IRepository<RegistroLlamadaExterna, Guid> repository)
    {
        _repository = repository;
    }

    public async Task<MetricasIntegracionDto> GetAsync(MetricasIntegracionInputDto input)
    {
        var hasta = (input.Hasta ?? DateTime.UtcNow).ToUniversalTime();
        var desde = (input.Desde ?? hasta.AddDays(-DiasPorDefecto)).ToUniversalTime();

        if (desde > hasta)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.RangoFechasInvalido)
                .WithData("Detalle", "El rango de fechas es inválido.");
        }

        var registros = await AsyncExecuter.ToListAsync(
            (await _repository.GetQueryableAsync())
                .Where(x => x.Fecha >= desde && x.Fecha <= hasta));

        var exitosas = registros.Count(x => x.Resultado == ResultadoLlamadaExterna.Encontrado);

        var porTipo = registros
            .GroupBy(x => x.Tipo)
            .OrderBy(x => x.Key)
            .Select(grupo => new MetricaPorTipoDto
            {
                Tipo = grupo.Key,
                Total = grupo.Count(),
                Exitosas = grupo.Count(x => x.Resultado == ResultadoLlamadaExterna.Encontrado),
                DuracionPromedioMs = grupo.Any() ? grupo.Average(x => x.DuracionMs) : 0
            })
            .ToList();

        return new MetricasIntegracionDto
        {
            TotalLlamadas = registros.Count,
            Exitosas = exitosas,
            NoEncontradas = registros.Count(x => x.Resultado == ResultadoLlamadaExterna.NoEncontrado),
            LimiteDeConsultas = registros.Count(x => x.Resultado == ResultadoLlamadaExterna.LimiteDeConsultas),
            ProveedorNoDisponible = registros.Count(x => x.Resultado == ResultadoLlamadaExterna.ProveedorNoDisponible),
            Errores = registros.Count(x => x.Resultado == ResultadoLlamadaExterna.Error),
            TasaExito = registros.Count == 0 ? 0 : Math.Round(exitosas * 100d / registros.Count, 1),
            DuracionPromedioMs = registros.Count == 0 ? 0 : Math.Round(registros.Average(x => x.DuracionMs), 1),
            PorTipo = porTipo
        };
    }
}
