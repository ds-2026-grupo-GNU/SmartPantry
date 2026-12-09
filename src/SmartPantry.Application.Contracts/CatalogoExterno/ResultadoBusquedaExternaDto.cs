using System.Collections.Generic;

namespace SmartPantry.CatalogoExterno;

public class ResultadoBusquedaExternaDto
{
    public EstadoConsultaProductoExterno Estado { get; set; }

    public IReadOnlyList<ProductoExternoDto> Productos { get; set; } = [];

    // La consulta efectivamente enviada al proveedor (texto ya normalizado).
    public string? Consulta { get; set; }

    // RF-06: datos de paginación. Total puede ser null si el proveedor no lo informa.
    public long? Total { get; set; }
    public int Pagina { get; set; }
    public int TamanoPagina { get; set; }
}
