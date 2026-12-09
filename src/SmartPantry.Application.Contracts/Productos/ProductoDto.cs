using System;
using Volo.Abp.Application.Dtos;

namespace SmartPantry.Productos;

public class ProductoDto : EntityDto<Guid>
{
    public string Nombre { get; set; } = string.Empty;
    public string? CodigoBarras { get; set; }
    public string? Marca { get; set; }
    public string? ImagenUrl { get; set; }
    public string? Categorias { get; set; }
    public string? Ingredientes { get; set; }
    public string? Alergenos { get; set; }
    public string? NutriScore { get; set; }
    public int? Nova { get; set; }

    // RF-09 / HU-06: se muestra al usuario de dónde salieron los datos.
    public string? FuenteDatos { get; set; }
    public DateTime? FechaConsulta { get; set; }
}
