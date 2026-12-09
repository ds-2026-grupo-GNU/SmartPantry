using System;
using System.Collections.Generic;

namespace SmartPantry.Preferencias;

/// <summary>
/// Resultado informativo de comparar un producto con las preferencias del usuario.
/// No es un diagnóstico ni una garantía: "NoVerificable" significa que faltan datos.
/// </summary>
public class EvaluacionProductoDto
{
    public Guid ProductoId { get; set; }

    public EstadoEvaluacionPreferencias Estado { get; set; }

    public IReadOnlyList<string> Coincidencias { get; set; } = [];

    // Indica si el usuario quiere ver las alertas en pantalla (RF-03).
    public bool MostrarAlertas { get; set; }
}
