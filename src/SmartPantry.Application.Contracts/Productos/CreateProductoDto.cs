using System.ComponentModel.DataAnnotations;

namespace SmartPantry.Productos;

public class CreateProductoDto
{
    [Required]
    [StringLength(ProductoConsts.MaxNombreLength)]
    public string Nombre { get; set; } = string.Empty;

    // RF-08: alta manual opcional con código de barras y datos descriptivos.
    [RegularExpression(ProductoConsts.CodigoBarrasRegex,
        ErrorMessage = "El código de barras debe tener entre 8 y 14 dígitos.")]
    public string? CodigoBarras { get; set; }

    [StringLength(ProductoConsts.MaxMarcaLength)]
    public string? Marca { get; set; }

    [StringLength(ProductoConsts.MaxCategoriasLength)]
    public string? Categorias { get; set; }

    [StringLength(ProductoConsts.MaxIngredientesLength)]
    public string? Ingredientes { get; set; }

    [StringLength(ProductoConsts.MaxAlergenosLength)]
    public string? Alergenos { get; set; }

    [StringLength(ProductoConsts.MaxNutriScoreLength)]
    public string? NutriScore { get; set; }

    [Range(1, 4)]
    public int? Nova { get; set; }
}
