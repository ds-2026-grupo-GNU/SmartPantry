using System;
using System.Collections.Generic;
using System.Linq;
using SmartPantry.Productos;

namespace SmartPantry.Preferencias;

public class ResultadoEvaluacionPreferencias
{
    public EstadoEvaluacionPreferencias Estado { get; }

    /// <summary>Términos configurados por el usuario que coincidieron con los datos del producto.</summary>
    public IReadOnlyList<string> Coincidencias { get; }

    public ResultadoEvaluacionPreferencias(
        EstadoEvaluacionPreferencias estado,
        IReadOnlyList<string>? coincidencias = null)
    {
        Estado = estado;
        Coincidencias = coincidencias ?? Array.Empty<string>();
    }

    public static ResultadoEvaluacionPreferencias SinPreferencias() =>
        new(EstadoEvaluacionPreferencias.SinPreferencias);

    public static ResultadoEvaluacionPreferencias NoVerificable() =>
        new(EstadoEvaluacionPreferencias.NoVerificable);

    public static ResultadoEvaluacionPreferencias SinCoincidencias() =>
        new(EstadoEvaluacionPreferencias.SinCoincidencias);

    public static ResultadoEvaluacionPreferencias Coincidencia(IReadOnlyList<string> coincidencias) =>
        new(EstadoEvaluacionPreferencias.Coincidencia, coincidencias);
}

/// <summary>
/// Regla reutilizable (RF-12): compara alérgenos e ingredientes disponibles del producto
/// con las preferencias del usuario. No es un diagnóstico. Si falta información para
/// verificar, el resultado es "no verificable", nunca "sin riesgo".
/// </summary>
public static class EvaluadorPreferencias
{
    public static ResultadoEvaluacionPreferencias Evaluar(
        string? alergenosProducto,
        string? ingredientesProducto,
        IEnumerable<string>? alergenosVigilar,
        IEnumerable<string>? ingredientesVigilar)
    {
        var alergenos = (alergenosVigilar ?? Array.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var ingredientes = (ingredientesVigilar ?? Array.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (alergenos.Count == 0 && ingredientes.Count == 0)
        {
            return ResultadoEvaluacionPreferencias.SinPreferencias();
        }

        var hayAlergenos = !string.IsNullOrWhiteSpace(alergenosProducto);
        var hayIngredientes = !string.IsNullOrWhiteSpace(ingredientesProducto);

        if (!hayAlergenos && !hayIngredientes)
        {
            return ResultadoEvaluacionPreferencias.NoVerificable();
        }

        var coincidencias = new List<string>();

        foreach (var preferencia in alergenos)
        {
            // Un alérgeno puede estar declarado como alérgeno o mencionado entre los ingredientes.
            if (Coincide(preferencia, alergenosProducto, ingredientesProducto, usarAlias: true))
            {
                coincidencias.Add(preferencia);
            }
        }

        foreach (var preferencia in ingredientes)
        {
            if (Coincide(preferencia, alergenosProducto, ingredientesProducto, usarAlias: false))
            {
                coincidencias.Add(preferencia);
            }
        }

        if (coincidencias.Count > 0)
        {
            return ResultadoEvaluacionPreferencias.Coincidencia(
                coincidencias.Distinct(StringComparer.OrdinalIgnoreCase).ToList());
        }

        // Sin coincidencias sólo es concluyente si están ambos conjuntos de datos.
        if (!hayAlergenos || !hayIngredientes)
        {
            return ResultadoEvaluacionPreferencias.NoVerificable();
        }

        return ResultadoEvaluacionPreferencias.SinCoincidencias();
    }

    public static ResultadoEvaluacionPreferencias Evaluar(Producto producto, PreferenciaAlimentaria? preferencias)
    {
        return Evaluar(
            producto.Alergenos,
            producto.Ingredientes,
            preferencias?.ObtenerAlergenos(),
            preferencias?.ObtenerIngredientes());
    }

    private static bool Coincide(
        string preferencia,
        string? alergenosProducto,
        string? ingredientesProducto,
        bool usarAlias)
    {
        var terminos = usarAlias
            ? AlergenosComunes.ObtenerAlias(preferencia)
            : new[] { preferencia };

        return terminos.Any(termino =>
            TerminosPreferencia.ContieneTermino(alergenosProducto, termino) ||
            TerminosPreferencia.ContieneTermino(ingredientesProducto, termino));
    }
}
