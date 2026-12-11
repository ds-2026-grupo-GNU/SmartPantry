using System;
using Shouldly;
using Xunit;

namespace SmartPantry.Despensa;

public class CalculadoraVencimiento_Tests
{
    private static readonly DateTime Hoy = new(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Deberia_Informar_Sin_Fecha()
    {
        var (estado, dias) = CalculadoraVencimiento.Calcular(null, Hoy, 3);

        estado.ShouldBe(EstadoVencimientoItem.SinFecha);
        dias.ShouldBeNull();
    }

    [Theory]
    [InlineData(-1, EstadoVencimientoItem.Vencido, -1)]
    [InlineData(0, EstadoVencimientoItem.VenceHoy, 0)]
    [InlineData(3, EstadoVencimientoItem.ProximoAVencer, 3)]
    [InlineData(4, EstadoVencimientoItem.Vigente, 4)]
    public void Deberia_Calcular_Estado_Segun_El_Umbral(int desplazamiento, EstadoVencimientoItem esperado, int diasEsperados)
    {
        var (estado, dias) = CalculadoraVencimiento.Calcular(Hoy.AddDays(desplazamiento), Hoy, 3);

        estado.ShouldBe(esperado);
        dias.ShouldBe(diasEsperados);
    }

    [Fact]
    public void Deberia_Respetar_Un_Umbral_Configurado_Mayor()
    {
        var (estado, _) = CalculadoraVencimiento.Calcular(Hoy.AddDays(10), Hoy, 10);

        estado.ShouldBe(EstadoVencimientoItem.ProximoAVencer);
    }
}
