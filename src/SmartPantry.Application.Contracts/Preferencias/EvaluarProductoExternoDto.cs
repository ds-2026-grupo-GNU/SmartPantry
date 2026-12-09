using System.ComponentModel.DataAnnotations;
using SmartPantry.Productos;

namespace SmartPantry.Preferencias;

/// <summary>
/// Datos disponibles de un producto externo para compararlos con las preferencias
/// del usuario antes de guardarlo (RF-12). No se persisten datos del proveedor.
/// </summary>
public class EvaluarProductoExternoDto
{
    [StringLength(ProductoConsts.MaxAlergenosLength)]
    public string? Alergenos { get; set; }

    [StringLength(ProductoConsts.MaxIngredientesLength)]
    public string? Ingredientes { get; set; }
}
