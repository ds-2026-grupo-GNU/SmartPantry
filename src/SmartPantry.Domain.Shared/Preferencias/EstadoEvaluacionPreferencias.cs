using System.Text.Json.Serialization;

namespace SmartPantry.Preferencias;

/// <summary>
/// Resultado de comparar un producto con las preferencias alimentarias del usuario.
/// Es informativo: nunca representa un diagnóstico ni una garantía de aptitud.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EstadoEvaluacionPreferencias
{
    /// <summary>El usuario no configuró alérgenos ni ingredientes a vigilar.</summary>
    SinPreferencias,

    /// <summary>Hay datos del producto y no se encontraron coincidencias.</summary>
    SinCoincidencias,

    /// <summary>Se encontraron coincidencias con las preferencias del usuario.</summary>
    Coincidencia,

    /// <summary>Faltan datos en el producto: no se puede verificar (no equivale a "sin riesgo").</summary>
    NoVerificable
}
