using System.Collections.Generic;

namespace SmartPantry.Preferencias;

public class PreferenciaAlimentariaDto
{
    public IReadOnlyList<string> Alergenos { get; set; } = [];

    public IReadOnlyList<string> Ingredientes { get; set; } = [];

    public bool MostrarAlertas { get; set; }

    // RF-13: umbral en días configurable por el usuario.
    public int DiasUmbralVencimiento { get; set; }

    public bool TienePreferencias { get; set; }
}
