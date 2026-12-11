using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SmartPantry.Application.Tests.TestSupport;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Xunit;

namespace SmartPantry.IntegracionExterna;

/// <summary>
/// Caso de uso de métricas de integración: filtrado por fechas, consolidado por
/// resultado y por tipo, con repositorio falso.
/// </summary>
public class MetricasIntegracionAppServiceTests
{
    private readonly IRepository<RegistroLlamadaExterna, Guid> _repository =
        Substitute.For<IRepository<RegistroLlamadaExterna, Guid>>();

    private readonly IAsyncQueryableExecuter _ejecutor = PruebasUnitariasHelper.CrearEjecutor();
    private readonly List<RegistroLlamadaExterna> _registros = [];
    private readonly MetricasIntegracionAppService _appService;

    private static readonly DateTime Desde = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Hasta = new(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);

    public MetricasIntegracionAppServiceTests()
    {
        _repository.GetQueryableAsync().Returns(_ => Task.FromResult(_registros.AsQueryable()));
        _repository.AsyncExecuter.Returns(_ejecutor);

        _appService = new MetricasIntegracionAppService(_repository);
        PruebasUnitariasHelper.ConfigurarAppService(
            _appService,
            PruebasUnitariasHelper.CrearUsuario(Guid.NewGuid()),
            _ejecutor);
    }

    [Fact]
    public async Task Deberia_Calcular_El_Consolidado_Por_Resultado()
    {
        Agregar(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.Encontrado, 100);
        Agregar(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.Encontrado, 200);
        Agregar(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.NoEncontrado, 300);
        Agregar(TipoLlamadaExterna.TextoLibre, ResultadoLlamadaExterna.Error, 400);

        var resultado = await _appService.GetAsync(new MetricasIntegracionInputDto
        {
            Desde = Desde,
            Hasta = Hasta
        });

        resultado.TotalLlamadas.ShouldBe(4);
        resultado.Exitosas.ShouldBe(2);
        resultado.NoEncontradas.ShouldBe(1);
        resultado.Errores.ShouldBe(1);
        resultado.LimiteDeConsultas.ShouldBe(0);
        resultado.ProveedorNoDisponible.ShouldBe(0);
        resultado.TasaExito.ShouldBe(50);
        resultado.DuracionPromedioMs.ShouldBe(250);
    }

    [Fact]
    public async Task Deberia_Agrupar_Por_Tipo_Ordenado()
    {
        Agregar(TipoLlamadaExterna.TextoLibre, ResultadoLlamadaExterna.Encontrado, 50);
        Agregar(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.Encontrado, 100);
        Agregar(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.NoEncontrado, 300);

        var resultado = await _appService.GetAsync(new MetricasIntegracionInputDto
        {
            Desde = Desde,
            Hasta = Hasta
        });

        resultado.PorTipo.Count.ShouldBe(2);
        resultado.PorTipo[0].Tipo.ShouldBe(TipoLlamadaExterna.CodigoBarras);
        resultado.PorTipo[0].Total.ShouldBe(2);
        resultado.PorTipo[0].Exitosas.ShouldBe(1);
        resultado.PorTipo[0].DuracionPromedioMs.ShouldBe(200);
        resultado.PorTipo[1].Tipo.ShouldBe(TipoLlamadaExterna.TextoLibre);
    }

    [Fact]
    public async Task Deberia_Excluir_Registros_Fuera_Del_Rango()
    {
        Agregar(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.Encontrado, 100, Desde.AddDays(-1));
        Agregar(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.Encontrado, 100, Hasta.AddDays(1));
        Agregar(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.Encontrado, 100);

        var resultado = await _appService.GetAsync(new MetricasIntegracionInputDto
        {
            Desde = Desde,
            Hasta = Hasta
        });

        resultado.TotalLlamadas.ShouldBe(1);
    }

    [Fact]
    public async Task Deberia_Rechazar_Un_Rango_Invalido()
    {
        var excepcion = await Should.ThrowAsync<BusinessException>(() =>
            _appService.GetAsync(new MetricasIntegracionInputDto
            {
                Desde = Hasta,
                Hasta = Desde
            }));

        excepcion.Code.ShouldBe(SmartPantryDomainErrorCodes.RangoFechasInvalido);
    }

    [Fact]
    public async Task Deberia_Devolver_Ceros_Cuando_No_Hay_Registros()
    {
        var resultado = await _appService.GetAsync(new MetricasIntegracionInputDto
        {
            Desde = Desde,
            Hasta = Hasta
        });

        resultado.TotalLlamadas.ShouldBe(0);
        resultado.TasaExito.ShouldBe(0);
        resultado.DuracionPromedioMs.ShouldBe(0);
        resultado.PorTipo.ShouldBeEmpty();
    }

    private void Agregar(
        TipoLlamadaExterna tipo,
        ResultadoLlamadaExterna resultado,
        int duracionMs,
        DateTime? fecha = null)
    {
        _registros.Add(new RegistroLlamadaExterna(
            Guid.NewGuid(),
            tipo,
            resultado,
            duracionMs,
            "prueba",
            fecha ?? Desde.AddDays(1)));
    }
}
