using System;
using System.Collections.Generic;
using SmartPantry.IntegracionExterna;

namespace SmartPantry.IntegracionExterna;

public class MetricasIntegracionInputDto
{
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
}

public class MetricaPorTipoDto
{
    public TipoLlamadaExterna Tipo { get; set; }
    public int Total { get; set; }
    public int Exitosas { get; set; }
    public double DuracionPromedioMs { get; set; }
}

public class MetricasIntegracionDto
{
    public int TotalLlamadas { get; set; }
    public int Exitosas { get; set; }
    public int NoEncontradas { get; set; }
    public int LimiteDeConsultas { get; set; }
    public int ProveedorNoDisponible { get; set; }
    public int Errores { get; set; }

    // Porcentaje entre 0 y 100.
    public double TasaExito { get; set; }
    public double DuracionPromedioMs { get; set; }

    public IReadOnlyList<MetricaPorTipoDto> PorTipo { get; set; } = [];
}
