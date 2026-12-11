using Shouldly;
using Xunit;

namespace SmartPantry.Preferencias;

public class EvaluadorPreferencias_Tests
{
    [Fact]
    public void Deberia_Informar_Sin_Preferencias()
    {
        var resultado = EvaluadorPreferencias.Evaluar("milk", "sugar", [], []);

        resultado.Estado.ShouldBe(EstadoEvaluacionPreferencias.SinPreferencias);
    }

    [Fact]
    public void Deberia_Informar_No_Verificable_Si_Faltan_Datos()
    {
        var resultado = EvaluadorPreferencias.Evaluar(null, null, ["leche"], []);

        resultado.Estado.ShouldBe(EstadoEvaluacionPreferencias.NoVerificable);
    }

    [Fact]
    public void Deberia_Detectar_Alergeno_Con_Alias_En_Ingles()
    {
        var resultado = EvaluadorPreferencias.Evaluar("milk, nuts", "sugar", ["leche"], []);

        resultado.Estado.ShouldBe(EstadoEvaluacionPreferencias.Coincidencia);
        resultado.Coincidencias.ShouldContain("leche");
    }

    [Fact]
    public void Deberia_Detectar_Ingrediente_Como_Palabra_Completa()
    {
        // "sal" no debe coincidir con "salchicha".
        var sinCoincidencia = EvaluadorPreferencias.Evaluar("soja", "salchicha, agua", [], ["sal"]);
        sinCoincidencia.Estado.ShouldBe(EstadoEvaluacionPreferencias.SinCoincidencias);

        var conCoincidencia = EvaluadorPreferencias.Evaluar("soja", "agua, sal", [], ["sal"]);
        conCoincidencia.Estado.ShouldBe(EstadoEvaluacionPreferencias.Coincidencia);
    }

    [Fact]
    public void Deberia_Informar_No_Verificable_Si_Solo_Hay_Uno_De_Los_Dos_Conjuntos()
    {
        // Hay alérgenos pero no ingredientes: no se puede concluir "sin coincidencias".
        var resultado = EvaluadorPreferencias.Evaluar("soja", null, ["leche"], []);

        resultado.Estado.ShouldBe(EstadoEvaluacionPreferencias.NoVerificable);
    }
}
