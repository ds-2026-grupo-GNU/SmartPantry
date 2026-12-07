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
}
