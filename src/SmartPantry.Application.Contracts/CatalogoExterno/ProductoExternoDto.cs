namespace SmartPantry.CatalogoExterno;

/// <summary>
/// Contrato público de un producto del catálogo externo. Es una traducción propia:
/// el JSON del proveedor nunca llega al cliente Angular (RF-09, guía técnica).
/// Los campos no informados por el proveedor quedan en null.
/// </summary>
public class ProductoExternoDto
{
    public EstadoConsultaProductoExterno Estado { get; set; }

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
