using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SmartPantry.CatalogoExterno;

/// <summary>
/// Búsqueda por texto libre en el catálogo externo (RF-06).
/// </summary>
public interface IExternalProductSearchClient
{
    Task<ExternalProductSearchResult> SearchAsync(
        string query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
