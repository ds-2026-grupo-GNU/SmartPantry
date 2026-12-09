using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace SmartPantry.IntegracionExterna;

/// <summary>
/// El registrador de métricas nunca debe romper la operación principal:
/// persiste el registro y, si falla, sólo deja una advertencia en el log.
/// </summary>
public class RegistradorLlamadasExternasTests
{
    private readonly IRepository<RegistroLlamadaExterna, Guid> _repository =
        Substitute.For<IRepository<RegistroLlamadaExterna, Guid>>();

    private readonly ILogger<RegistradorLlamadasExternas> _logger =
        Substitute.For<ILogger<RegistradorLlamadasExternas>>();

    private readonly RegistradorLlamadasExternas _registrador;

    public RegistradorLlamadasExternasTests()
    {
        _registrador = new RegistradorLlamadasExternas(_repository, _logger);
    }

    [Fact]
    public async Task Deberia_Guardar_El_Registro_Con_Los_Datos_De_La_Llamada()
    {
        await _registrador.RegistrarAsync(
            TipoLlamadaExterna.TextoLibre,
            ResultadoLlamadaExterna.Encontrado,
            42,
            "buscar");

        await _repository.Received(1).InsertAsync(
            Arg.Is<RegistroLlamadaExterna>(r =>
                r.Tipo == TipoLlamadaExterna.TextoLibre &&
                r.Resultado == ResultadoLlamadaExterna.Encontrado &&
                r.DuracionMs == 42 &&
                r.Operacion == "buscar"),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task No_Deberia_Propagar_Un_Error_Al_Guardar_La_Metrica()
    {
        _repository
            .InsertAsync(Arg.Any<RegistroLlamadaExterna>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<RegistroLlamadaExterna>(
                new InvalidOperationException("base no disponible")));

        await _registrador.RegistrarAsync(
            TipoLlamadaExterna.CodigoBarras,
            ResultadoLlamadaExterna.Error,
            5,
            "obtener");

        _logger.Received(1).Log(
            LogLevel.Warning,
            Arg.Any<EventId>(),
            Arg.Any<object>(),
            Arg.Any<Exception?>(),
            Arg.Any<Func<object, Exception?, string>>());
    }
}
