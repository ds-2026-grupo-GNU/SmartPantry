using System;

namespace SmartPantry.Despensa;

/// <summary>
/// Cálculo reutilizable del estado de vencimiento (RF-13). Compara por día
/// calendario en UTC y usa el umbral configurado por el usuario.
/// </summary>
public static class CalculadoraVencimiento
{
    public static (EstadoVencimientoItem Estado, int? DiasParaVencer) Calcular(
        DateTime? fechaVencimiento,
        DateTime fechaReferenciaUtc,
        int diasUmbral)
    {
        if (!fechaVencimiento.HasValue)
        {
            return (EstadoVencimientoItem.SinFecha, null);
        }

        var hoy = fechaReferenciaUtc.Date;
        var fecha = fechaVencimiento.Value.Date;
        var dias = (fecha - hoy).Days;

        if (dias < 0)
        {
            return (EstadoVencimientoItem.Vencido, dias);
        }

        if (dias == 0)
        {
            return (EstadoVencimientoItem.VenceHoy, dias);
        }

        if (dias <= diasUmbral)
        {
            return (EstadoVencimientoItem.ProximoAVencer, dias);
        }

        return (EstadoVencimientoItem.Vigente, dias);
    }
}
