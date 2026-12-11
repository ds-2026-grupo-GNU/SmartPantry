using System.Threading.Tasks;
using SmartPantry.IntegracionExterna;

namespace SmartPantry.IntegracionExterna;

/// <summary>
/// Registra el resultado de una llamada al proveedor externo para las métricas de
/// HU-05. Un fallo al registrar nunca debe romper la operación principal.
/// </summary>
public interface IRegistradorLlamadasExternas
{
    Task RegistrarAsync(
        TipoLlamadaExterna tipo,
        ResultadoLlamadaExterna resultado,
        int duracionMs,
        string? operacion);
}
