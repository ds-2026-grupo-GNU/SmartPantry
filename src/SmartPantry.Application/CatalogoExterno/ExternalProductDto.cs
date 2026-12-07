namespace SmartPantry.CatalogoExterno;

/// <summary>
/// Datos normalizados del catálogo externo. Es un tipo interno de la capa de
/// aplicación: nunca se expone tal cual al cliente Angular.
/// </summary>
public class ExternalProductDto
{
    public string? CodigoBarras { get; set; }
    public string? Nombre { get; set; }
    public string? Marca { get; set; }
    public string? ImagenUrl { get; set; }
    public string? Categorias { get; set; }
    public string? Ingredientes { get; set; }
    public string? Alergenos { get; set; }
    public string? NutriScore { get; set; }
    public int? Nova { get; set; }
}
