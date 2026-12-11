using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartPantry.Preferencias;

/// <summary>
/// Alérgenos de declaración obligatoria (UE) con alias en español e inglés.
/// Se usan para que una preferencia escrita en español ("leche") también
/// encuentre el dato del proveedor, que suele venir en inglés ("milk").
/// </summary>
public static class AlergenosComunes
{
    private static readonly IReadOnlyDictionary<string, string[]> Alias =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["leche"] = ["leche", "lacteo", "lacteos", "milk", "dairy"],
            ["huevo"] = ["huevo", "huevos", "egg", "eggs"],
            ["gluten"] = ["gluten", "trigo", "wheat", "cebada", "barley", "centeno", "rye", "avena", "oats"],
            ["soja"] = ["soja", "soya", "soy", "soybean", "soybeans"],
            ["frutos secos"] = ["frutos secos", "nuez", "nueces", "almendra", "almendras", "avellana", "avellanas", "nuts", "hazelnut", "almond"],
            ["mani"] = ["mani", "cacahuete", "cacahuetes", "peanut", "peanuts"],
            ["pescado"] = ["pescado", "fish"],
            ["mariscos"] = ["marisco", "mariscos", "crustacean", "crustaceans", "shellfish"],
            ["sesamo"] = ["sesamo", "sesame"],
            ["mostaza"] = ["mostaza", "mustard"],
            ["apio"] = ["apio", "celery"],
            ["sulfitos"] = ["sulfito", "sulfitos", "sulphite", "sulphites", "sulfite", "sulfites"],
            ["altramuces"] = ["altramuz", "altramuces", "lupin", "lupins"],
            ["moluscos"] = ["molusco", "moluscos", "mollusc", "molluscs"]
        };

    /// <summary>
    /// Devuelve todos los alias del grupo al que pertenece el término.
    /// Si el término no es un alérgeno común, se devuelve tal cual.
    /// </summary>
    public static IReadOnlyList<string> ObtenerAlias(string termino)
    {
        var normalizado = TerminosPreferencia.Normalizar(termino);

        foreach (var entrada in Alias)
        {
            if (entrada.Value.Any(alias => TerminosPreferencia.Normalizar(alias) == normalizado))
            {
                return entrada.Value;
            }
        }

        return new[] { termino };
    }

    public static IReadOnlyList<string> NombresCanonicos => Alias.Keys.ToList();
}
