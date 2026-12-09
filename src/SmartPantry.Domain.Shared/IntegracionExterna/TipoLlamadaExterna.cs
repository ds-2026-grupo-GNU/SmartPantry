using System.Text.Json.Serialization;

namespace SmartPantry.IntegracionExterna;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TipoLlamadaExterna
{
    CodigoBarras,
    TextoLibre
}
