using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SmartPantry.Preferencias;

/// <summary>
/// Utilidades para normalizar y comparar términos de preferencias alimentarias.
/// La comparación ignora mayúsculas, acentos y espacios sobrantes.
/// </summary>
public static class TerminosPreferencia
{
    private static readonly char[] Separadores = [',', ';', '\n', '\r'];

    public static IReadOnlyList<string> Separar(string? lista)
    {
        if (string.IsNullOrWhiteSpace(lista))
        {
            return Array.Empty<string>();
        }

        return lista
            .Split(Separadores, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<string> Limpiar(IEnumerable<string>? terminos, int maxLength)
    {
        var limpios = (terminos ?? Array.Empty<string>())
            .Select(x => x?.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var termino in limpios)
        {
            if (termino.Length > PreferenciaAlimentariaConsts.MaxTerminoLength)
            {
                throw new ArgumentException(
                    $"Cada término puede tener hasta {PreferenciaAlimentariaConsts.MaxTerminoLength} caracteres.",
                    nameof(terminos));
            }
        }

        var unido = Unir(limpios);
        if (unido != null && unido.Length > maxLength)
        {
            throw new ArgumentException($"La lista supera el máximo de {maxLength} caracteres.", nameof(terminos));
        }

        return limpios;
    }

    public static string? Unir(IEnumerable<string>? terminos)
    {
        var limpios = (terminos ?? Array.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return limpios.Count == 0 ? null : string.Join(", ", limpios);
    }

    public static string Normalizar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return string.Empty;
        }

        var descompuesto = valor.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(descompuesto.Length);

        foreach (var caracter in descompuesto)
        {
            var categoria = CharUnicodeInfo.GetUnicodeCategory(caracter);
            if (categoria == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(char.IsLetterOrDigit(caracter) ? caracter : ' ');
        }

        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// Indica si el término aparece en el texto como palabra o frase completa,
    /// evitando coincidencias parciales como "sal" dentro de "salchicha".
    /// </summary>
    public static bool ContieneTermino(string? texto, string? termino)
    {
        var textoNormalizado = Normalizar(texto);
        var terminoNormalizado = Normalizar(termino);

        if (textoNormalizado.Length == 0 || terminoNormalizado.Length == 0)
        {
            return false;
        }

        var indice = textoNormalizado.IndexOf(terminoNormalizado, StringComparison.Ordinal);
        while (indice >= 0)
        {
            var antesOk = indice == 0 || textoNormalizado[indice - 1] == ' ';
            var despuesIndice = indice + terminoNormalizado.Length;
            var despuesOk = despuesIndice == textoNormalizado.Length || textoNormalizado[despuesIndice] == ' ';

            if (antesOk && despuesOk)
            {
                return true;
            }

            indice = textoNormalizado.IndexOf(terminoNormalizado, indice + 1, StringComparison.Ordinal);
        }

        return false;
    }
}
