namespace SmartPantry.Productos;

public static class ProductoConsts
{
    public const int MaxNombreLength = 128;
    public const int MaxCodigoBarrasLength = 14;
    public const int MinCodigoBarrasLength = 8;
    public const int MaxMarcaLength = 128;
    public const int MaxImagenUrlLength = 512;
    public const int MaxCategoriasLength = 1024;
    public const int MaxIngredientesLength = 4096;
    public const int MaxAlergenosLength = 1024;
    public const int MaxNutriScoreLength = 2;
    public const int MaxFuenteDatosLength = 64;

    public const string FuenteOpenFoodFacts = "Open Food Facts";
    public const string FuenteCargaManual = "Carga manual";

    // Un código de barras de Open Food Facts es numérico y tiene entre 8 y 14 dígitos.
    public const string CodigoBarrasRegex = @"^\d{8,14}$";

    // RF-07: búsqueda por texto libre en el catálogo externo.
    public const int MinConsultaTextoLength = 2;
    public const int MaxConsultaTextoLength = 100;
    public const int MaxResultadosBusqueda = 20;
    public const int ResultadosBusquedaPorDefecto = 10;
    public const int MaxPaginaBusqueda = 1000;
}
