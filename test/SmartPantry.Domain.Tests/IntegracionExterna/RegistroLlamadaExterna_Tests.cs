using System;
using Shouldly;
using Xunit;

namespace SmartPantry.IntegracionExterna;

/// <summary>
/// Reglas del registro de llamadas externas: duración no negativa, operación acotada
/// y fecha normalizada a UTC. No guarda tokens ni contenido de respuestas.
/// </summary>
public class RegistroLlamadaExterna_Tests
{
    private static RegistroLlamadaExterna Crear(
        int duracionMs = 10,
        string? operacion = "buscar",
        DateTime? fecha = null) =>
        new(
            Guid.NewGuid(),
            TipoLlamadaExterna.CodigoBarras,
            ResultadoLlamadaExterna.Encontrado,
            duracionMs,
            operacion,
            fecha ?? DateTime.UtcNow);

    [Fact]
    public void Deberia_Guardar_Los_Datos_De_La_Llamada()
    {
        var fecha = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        var registro = Crear(duracionMs: 120, operacion: " obtener-producto ", fecha: fecha);

        registro.Tipo.ShouldBe(TipoLlamadaExterna.CodigoBarras);
        registro.Resultado.ShouldBe(ResultadoLlamadaExterna.Encontrado);
        registro.DuracionMs.ShouldBe(120);
        registro.Operacion.ShouldBe("obtener-producto");
        registro.Fecha.ShouldBe(fecha);
    }

    [Fact]
    public void Deberia_Evitar_Duraciones_Negativas()
    {
        Crear(duracionMs: -5).DuracionMs.ShouldBe(0);
    }

    [Fact]
    public void Deberia_Convertir_Operacion_En_Blanco_En_Nulo()
    {
        Crear(operacion: "   ").Operacion.ShouldBeNull();
    }

    [Fact]
    public void Deberia_Recortar_La_Operacion_Demasiado_Larga()
    {
        var larga = new string('x', IntegracionExternaConsts.MaxOperacionLength + 10);

        var registro = Crear(operacion: larga);

        registro.Operacion!.Length.ShouldBe(IntegracionExternaConsts.MaxOperacionLength);
    }

    [Fact]
    public void Deberia_Normalizar_Una_Fecha_Local_A_Utc()
    {
        var local = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Local);

        var registro = Crear(fecha: local);

        registro.Fecha.Kind.ShouldBe(DateTimeKind.Utc);
        registro.Fecha.ShouldBe(local.ToUniversalTime());
    }
}
