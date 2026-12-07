using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SmartPantry.Preferencias;

public class ActualizarPreferenciaAlimentariaDto
{
    public List<string>? Alergenos { get; set; }

    public List<string>? Ingredientes { get; set; }

    public bool MostrarAlertas { get; set; } = true;

    [Range(
        PreferenciaAlimentariaConsts.MinDiasUmbralVencimiento,
        PreferenciaAlimentariaConsts.MaxDiasUmbralVencimiento)]
    public int DiasUmbralVencimiento { get; set; } = PreferenciaAlimentariaConsts.DiasUmbralVencimientoPorDefecto;
}
