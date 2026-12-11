using System;
using Volo.Abp.Domain.Entities;

namespace SmartPantry.IntegracionExterna;

/// <summary>
/// Registro de una llamada al proveedor externo para métricas de integración (HU-05).
/// No guarda tokens, credenciales ni el contenido completo de la respuesta.
/// </summary>
public class RegistroLlamadaExterna : AggregateRoot<Guid>
{
    public TipoLlamadaExterna Tipo { get; private set; }
    public ResultadoLlamadaExterna Resultado { get; private set; }
    public int DuracionMs { get; private set; }
    public string? Operacion { get; private set; }
    public DateTime Fecha { get; private set; }

    protected RegistroLlamadaExterna()
    {
    }

    public RegistroLlamadaExterna(
        Guid id,
        TipoLlamadaExterna tipo,
        ResultadoLlamadaExterna resultado,
        int duracionMs,
        string? operacion,
        DateTime fecha) : base(id)
    {
        Tipo = tipo;
        Resultado = resultado;
        DuracionMs = duracionMs < 0 ? 0 : duracionMs;
        Operacion = string.IsNullOrWhiteSpace(operacion) ? null : operacion.Trim();
        if (Operacion != null && Operacion.Length > IntegracionExternaConsts.MaxOperacionLength)
        {
            Operacion = Operacion[..IntegracionExternaConsts.MaxOperacionLength];
        }

        Fecha = fecha.Kind == DateTimeKind.Utc ? fecha : fecha.ToUniversalTime();
    }
}
