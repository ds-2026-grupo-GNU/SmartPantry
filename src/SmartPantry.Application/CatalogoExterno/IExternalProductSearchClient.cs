using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SmartPantry.CatalogoExterno;

/// <summary>
/// Búsqueda por texto libre en el catálogo externo (RF-07).
/// </summary>
public interface IExternalProductSearchClient
{
    Task<IReadOnlyList<ExternalProductDto>> SearchAsync(
        string query,
        int maxResults,
        CancellationToken cancellationToken = default);
}
