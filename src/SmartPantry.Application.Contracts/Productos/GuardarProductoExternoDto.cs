using System.ComponentModel.DataAnnotations;

namespace SmartPantry.Productos;

/// <summary>
/// Datos ya obtenidos del catálogo externo que el usuario decide guardar (RF-08).
/// No vuelve a consultar al proveedor: recibe los campos para evitar llamadas duplicadas.
/// </summary>
public class GuardarProductoExternoDto
{
    [Required]
    [RegularExpression(ProductoConsts.CodigoBarrasRegex,
        ErrorMessage = "El código de barras debe tener entre 8 y 14 dígitos.")]
    public string CodigoBarras { get; set; } = string.Empty;

    [Required]
    [StringLength(ProductoConsts.MaxNombreLength)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(ProductoConsts.MaxMarcaLength)]
    public string? Marca { get; set; }

    [StringLength(ProductoConsts.MaxImagenUrlLength)]
    public string? ImagenUrl { get; set; }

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
