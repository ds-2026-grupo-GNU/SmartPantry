using System;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SmartPantry.Preferencias;

/// <summary>
/// Reglas de las preferencias alimentarias: normalización de términos, umbral
/// configurable y usuario obligatorio.
/// </summary>
public class PreferenciaAlimentaria_Tests
{
    private static PreferenciaAlimentaria Crear(Guid? usuarioId = null) =>
        new(Guid.NewGuid(), usuarioId ?? Guid.NewGuid());

    [Fact]
    public void Deberia_Iniciar_Sin_Preferencias_Y_Con_Valores_Por_Defecto()
    {
        var preferencias = Crear();

        preferencias.TienePreferencias().ShouldBeFalse();
        preferencias.MostrarAlertas.ShouldBeTrue();
        preferencias.DiasUmbralVencimiento.ShouldBe(
            PreferenciaAlimentariaConsts.DiasUmbralVencimientoPorDefecto);
        preferencias.ObtenerAlergenos().ShouldBeEmpty();
        preferencias.ObtenerIngredientes().ShouldBeEmpty();
    }

    [Fact]
    public void Deberia_Exigir_Un_Usuario()
    {
        var excepcion = Should.Throw<BusinessException>(
            () => new PreferenciaAlimentaria(Guid.NewGuid(), Guid.Empty));

        excepcion.Code.ShouldBe(SmartPantryDomainErrorCodes.PreferenciaUsuarioRequerido);
    }

    [Fact]
    public void Deberia_Normalizar_Y_Deduplicar_Los_Terminos()
    {
        var preferencias = Crear();

        preferencias.Actualizar(
            ["  Leche  ", "LECHE", "maní"],
            ["sal", " Sal "],
            mostrarAlertas: false,
            diasUmbralVencimiento: 7);

        preferencias.ObtenerAlergenos().ShouldBe(["Leche", "maní"]);
        preferencias.ObtenerIngredientes().ShouldBe(["sal"]);
        preferencias.MostrarAlertas.ShouldBeFalse();
        preferencias.DiasUmbralVencimiento.ShouldBe(7);
        preferencias.TienePreferencias().ShouldBeTrue();
    }

    [Fact]
    public void Deberia_Volver_A_Sin_Preferencias_Si_Se_Vacian_Las_Listas()
    {
        var preferencias = Crear();
        preferencias.Actualizar(["leche"], ["sal"], true, 3);

        preferencias.Actualizar(null, [], true, 3);

        preferencias.TienePreferencias().ShouldBeFalse();
    }

    [Theory]
    [InlineData(PreferenciaAlimentariaConsts.MinDiasUmbralVencimiento - 1)]
    [InlineData(PreferenciaAlimentariaConsts.MaxDiasUmbralVencimiento + 1)]
    public void Deberia_Rechazar_Un_Umbral_Fuera_De_Rango(int umbral)
    {
        var preferencias = Crear();

        Should.Throw<ArgumentOutOfRangeException>(
            () => preferencias.Actualizar([], [], true, umbral));
    }
}
