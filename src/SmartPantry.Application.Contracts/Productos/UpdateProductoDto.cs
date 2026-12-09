using System.ComponentModel.DataAnnotations;

namespace SmartPantry.Productos;

public class UpdateProductoDto
{
    [Required]
    [StringLength(ProductoConsts.MaxNombreLength)]
    public string Nombre { get; set; } = string.Empty;

    // Los datos descriptivos se pueden corregir manualmente. El código de barras no
    // cambia por esta vía: identifica al producto del catálogo externo.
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
