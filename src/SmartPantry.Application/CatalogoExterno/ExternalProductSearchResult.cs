using System.Collections.Generic;

namespace SmartPantry.CatalogoExterno;

/// <summary>
/// Resultado interno de una página de búsqueda externa. El total puede ser null
/// cuando el proveedor no lo informa; el AppService nunca expone este tipo.
/// </summary>
public class ExternalProductSearchResult
{
    public IReadOnlyList<ExternalProductDto> Productos { get; init; } = [];

    public long? Total { get; init; }
}
