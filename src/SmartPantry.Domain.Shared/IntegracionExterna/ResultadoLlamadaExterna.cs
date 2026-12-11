using System.Text.Json.Serialization;

namespace SmartPantry.IntegracionExterna;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ResultadoLlamadaExterna
{
    Encontrado,
    NoEncontrado,
    LimiteDeConsultas,
    ProveedorNoDisponible,
    Error
}
