using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SmartPantry.CatalogoExterno;

namespace SmartPantry.HttpApi.Host.CatalogoExterno;

/// <summary>
/// Búsqueda por texto libre usando Search-a-licious (el endpoint de búsqueda de
/// Open Food Facts). El JSON del proveedor se traduce a nuestro DTO interno; sólo
/// se piden los campos que el sistema necesita.
/// </summary>
public class SearchALiciousProductSearchClient : IExternalProductSearchClient
{
    private static readonly string[] Campos =
    [
        "code",
        "product_name",
        "product_name_es",
        "brands",
        "image_front_url",
        "categories",
        "ingredients_text",
        "ingredients_text_es",
        "allergens",
        "allergens_tags",
        "nutriscore_grade",
        "nova_group"
    ];

    private readonly HttpClient _httpClient;
    private readonly ILogger<SearchALiciousProductSearchClient> _logger;

    public SearchALiciousProductSearchClient(
        HttpClient httpClient,
        ILogger<SearchALiciousProductSearchClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<ExternalProductSearchResult> SearchAsync(
        string query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var body = new
        {
            q = query,
            page,
            page_size = pageSize,
            fields = Campos,
            langs = new[] { "es", "en" }
        };

        try
        {
            using var response = await _httpClient.PostAsJsonAsync("search", body, cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                _logger.LogWarning("Search-a-licious rate limit exceeded for query: {Query}", query);
                throw new ProveedorLimiteConsultasException();
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Search-a-licious returned status {StatusCode} for query: {Query}",
                    (int)response.StatusCode,
                    query);
                throw new ProveedorNoDisponibleException(
                    $"El proveedor externo respondió con el estado HTTP {(int)response.StatusCode}.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            if (!document.RootElement.TryGetProperty("hits", out var hits) ||
                hits.ValueKind != JsonValueKind.Array)
            {
                return new ExternalProductSearchResult();
            }

            var productos = new List<ExternalProductDto>();
            foreach (var hit in hits.EnumerateArray())
            {
                var producto = Mapear(hit);
                if (producto != null)
                {
                    productos.Add(producto);
                }
            }

            return new ExternalProductSearchResult
            {
                Productos = productos,
                Total = LeerTotal(document.RootElement)
            };
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Invalid response from Search-a-licious for query: {Query}", query);
            throw new ProveedorNoDisponibleException("La respuesta del proveedor externo no pudo interpretarse.", ex);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Error communicating with Search-a-licious for query: {Query}", query);
            throw new ProveedorNoDisponibleException("El catálogo externo de productos no está disponible.", ex);
        }
    }

    // Search-a-licious puede devolver el total como número o como objeto { value, ... }.
    private static long? LeerTotal(JsonElement raiz)
    {
        if (!raiz.TryGetProperty("count", out var count))
        {
            return null;
        }

        return count.ValueKind switch
        {
            JsonValueKind.Number when count.TryGetInt64(out var total) => total,
            JsonValueKind.Object
                when count.TryGetProperty("value", out var valor) &&
                     valor.ValueKind == JsonValueKind.Number &&
                     valor.TryGetInt64(out var totalObjeto) => totalObjeto,
            _ => null
        };
    }

    private static ExternalProductDto? Mapear(JsonElement hit)
    {
        var codigo = ObtenerTexto(hit, "code");
        var nombre = ObtenerTexto(hit, "product_name_es") ?? ObtenerTexto(hit, "product_name");

        if (string.IsNullOrWhiteSpace(codigo) && string.IsNullOrWhiteSpace(nombre))
        {
            return null;
        }

        return new ExternalProductDto
        {
            CodigoBarras = Limpiar(codigo),
            Nombre = Limpiar(nombre),
            Marca = NormalizarLista(hit, "brands"),
            ImagenUrl = Limpiar(ObtenerTexto(hit, "image_front_url")),
            Categorias = NormalizarLista(hit, "categories"),
            Ingredientes = Limpiar(ObtenerTexto(hit, "ingredients_text_es"))
                ?? Limpiar(ObtenerTexto(hit, "ingredients_text")),
            Alergenos = Limpiar(ObtenerTexto(hit, "allergens"))
                ?? NormalizarLista(hit, "allergens_tags"),
            NutriScore = Limpiar(ObtenerTexto(hit, "nutriscore_grade"))?.ToLowerInvariant(),
            Nova = NormalizarNova(hit, "nova_group")
        };
    }

    private static string? ObtenerTexto(JsonElement elemento, string propiedad)
    {
        if (!elemento.TryGetProperty(propiedad, out var valor))
        {
            return null;
        }

        return valor.ValueKind switch
        {
            JsonValueKind.String => valor.GetString(),
            JsonValueKind.Number => valor.GetRawText(),
            _ => null
        };
    }

    private static string? NormalizarLista(JsonElement elemento, string propiedad)
    {
        if (!elemento.TryGetProperty(propiedad, out var valor))
        {
            return null;
        }

        var valores = new List<string>();

        switch (valor.ValueKind)
        {
            case JsonValueKind.String:
                var texto = valor.GetString();
                if (!string.IsNullOrWhiteSpace(texto))
                {
                    valores.Add(texto);
                }
                break;

            case JsonValueKind.Array:
                foreach (var item in valor.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        var cadena = item.GetString();
                        if (!string.IsNullOrWhiteSpace(cadena))
                        {
                            valores.Add(cadena);
                        }
                    }
                }
                break;
        }

        var limpios = valores
            .Select(LimpiarEtiqueta)
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return limpios.Count == 0 ? null : string.Join(", ", limpios);
    }

    private static int? NormalizarNova(JsonElement elemento, string propiedad)
    {
        var texto = ObtenerTexto(elemento, propiedad);
        if (int.TryParse(texto, out var nova) && nova is >= 1 and <= 4)
        {
            return nova;
        }

        return null;
    }

    private static string? Limpiar(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    private static string LimpiarEtiqueta(string etiqueta)
    {
        var limpia = etiqueta.Trim();
        var separador = limpia.IndexOf(':');
        if (separador >= 0 && separador < limpia.Length - 1)
        {
            limpia = limpia[(separador + 1)..];
        }

        return limpia.Replace('-', ' ').Trim();
    }
}
