using System;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.EntityFrameworkCore;
using SmartPantry.IntegracionExterna;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace SmartPantry.IntegracionExterna;

public class MetricasIntegracion_Tests : SmartPantryEntityFrameworkCoreTestBase
{
    private readonly IMetricasIntegracionAppService _appService;
    private readonly IRepository<RegistroLlamadaExterna, Guid> _repository;

    public MetricasIntegracion_Tests()
    {
        _appService = GetRequiredService<IMetricasIntegracionAppService>();
        _repository = GetRequiredService<IRepository<RegistroLlamadaExterna, Guid>>();
    }

    [Fact]
    public async Task Deberia_Resumir_Las_Llamadas_Externas()
    {
        var ahora = DateTime.UtcNow;

        await WithUnitOfWorkAsync(async () =>
        {
            await _repository.InsertAsync(Nuevo(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.Encontrado, 100, ahora), autoSave: true);
            await _repository.InsertAsync(Nuevo(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.NoEncontrado, 200, ahora), autoSave: true);
            await _repository.InsertAsync(Nuevo(TipoLlamadaExterna.TextoLibre, ResultadoLlamadaExterna.Encontrado, 300, ahora), autoSave: true);
            await _repository.InsertAsync(Nuevo(TipoLlamadaExterna.TextoLibre, ResultadoLlamadaExterna.ProveedorNoDisponible, 400, ahora), autoSave: true);
        });

        var metricas = await _appService.GetAsync(new MetricasIntegracionInputDto());

        metricas.TotalLlamadas.ShouldBe(4);
        metricas.Exitosas.ShouldBe(2);
        metricas.NoEncontradas.ShouldBe(1);
        metricas.ProveedorNoDisponible.ShouldBe(1);
        metricas.TasaExito.ShouldBe(50);
        metricas.DuracionPromedioMs.ShouldBe(250);
        metricas.PorTipo.Count.ShouldBe(2);
        metricas.PorTipo.ShouldContain(x => x.Tipo == TipoLlamadaExterna.CodigoBarras && x.Total == 2);
        metricas.PorTipo.ShouldContain(x => x.Tipo == TipoLlamadaExterna.TextoLibre && x.Exitosas == 1);
    }

    [Fact]
    public async Task Deberia_Devolver_Ceros_Cuando_No_Hay_Registros()
    {
        var metricas = await _appService.GetAsync(new MetricasIntegracionInputDto
        {
            Desde = DateTime.UtcNow.AddDays(-1),
            Hasta = DateTime.UtcNow.AddDays(-1).AddHours(1)
        });

        metricas.TotalLlamadas.ShouldBe(0);
        metricas.TasaExito.ShouldBe(0);
        metricas.PorTipo.ShouldBeEmpty();
    }

    private static RegistroLlamadaExterna Nuevo(
        TipoLlamadaExterna tipo,
        ResultadoLlamadaExterna resultado,
        int duracionMs,
        DateTime fecha)
    {
        return new RegistroLlamadaExterna(Guid.NewGuid(), tipo, resultado, duracionMs, "prueba", fecha);
    }
}
