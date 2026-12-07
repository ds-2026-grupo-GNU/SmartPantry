using System.Text.Json.Serialization;

namespace SmartPantry.Despensa;

/// <summary>
/// Estado calculado de vencimiento de un ítem de despensa.
/// Las fechas se comparan por día calendario en UTC.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EstadoVencimientoItem
{
    SinFecha,
    Vencido,
    VenceHoy,
    ProximoAVencer,
    Vigente
}
