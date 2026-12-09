using System.ComponentModel.DataAnnotations;
using SmartPantry.Productos;

namespace SmartPantry.CatalogoExterno;

public class BuscarProductoExternoDto
{
    [Required]
    [StringLength(ProductoConsts.MaxConsultaTextoLength, MinimumLength = ProductoConsts.MinConsultaTextoLength)]
    public string Consulta { get; set; } = string.Empty;

    [Range(1, ProductoConsts.MaxResultadosBusqueda)]
    public int MaxResultados { get; set; } = ProductoConsts.ResultadosBusquedaPorDefecto;

    // RF-06: paginación de la búsqueda por texto.
    [Range(1, ProductoConsts.MaxPaginaBusqueda)]
    public int Pagina { get; set; } = 1;
}
