using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SmartPantry.CatalogoExterno;

namespace SmartPantry.HttpApi.Host.CatalogoExterno;

public class OpenFoodFactsProductCatalogClient : IExternalProductCatalogClient
{
    private const string Campos =
        "code,product_name,product_name_es,brands,image_front_url,categories," +
        "ingredients_text,ingredients_text_es,allergens,allergens_tags,nutriscore_grade,nova_group";

    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenFoodFactsProductCatalogClient> _logger;

    // Recibimos el HttpClient inyectado por IHttpClientFactory
    public OpenFoodFactsProductCatalogClient(
        HttpClient httpClient,
        ILogger<OpenFoodFactsProductCatalogClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<ExternalProductDto?> GetByBarcodeAsync(string barcode)
    {
        // Open Food Facts API v3 route (relativa a la BaseAddress configurada en el módulo)
        var requestUri = $"product/{Uri.EscapeDataString(barcode)}?fields={Uri.EscapeDataString(Campos)}";

        try
        {
            using var response = await _httpClient.GetAsync(requestUri);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                // El producto no existe en la base de datos externa
                return null;
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                // Límite de solicitudes excedido (429)
                _logger.LogWarning("Open Food Facts rate limit exceeded for barcode: {Barcode}", barcode);
                throw new ProveedorLimiteConsultasException();
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Open Food Facts returned status {StatusCode} for barcode: {Barcode}", (int)response.StatusCode, barcode);
                throw new ProveedorNoDisponibleException(
                    $"El proveedor externo respondió con el estado HTTP {(int)response.StatusCode}.");
            }

            // Deserializamos el JSON de respuesta a nuestra clase interna
            var offResponse = await response.Content.ReadFromJsonAsync<OffProductResponse>();

            if (offResponse?.Product == null)
            {
                return null;
            }

            var product = offResponse.Product;

            var nombre = NormalizarTexto(product.ProductNameEs) ?? NormalizarTexto(product.ProductName);
            if (nombre == null)
            {
                // Sin nombre no hay producto útil para el usuario.
                return null;
            }

            return new ExternalProductDto
            {
                CodigoBarras = NormalizarTexto(product.Code) ?? barcode,
                Nombre = nombre,
                Marca = NormalizarTexto(product.Brands),
                ImagenUrl = NormalizarTexto(product.ImageFrontUrl),
                Categorias = NormalizarTexto(product.Categories),
                Ingredientes = NormalizarTexto(product.IngredientsTextEs)
                    ?? NormalizarTexto(product.IngredientsText),
                Alergenos = NormalizarTexto(product.Allergens)
                    ?? NormalizarLista(product.AllergensTags),
                NutriScore = NormalizarTexto(product.NutriScore)?.ToLowerInvariant(),
                Nova = NormalizarNova(product.NovaGroup)
            };
        }
        catch (JsonException ex)
        {
            // El proveedor devolvió un JSON ilegible
            _logger.LogError(ex, "Invalid response from Open Food Facts API for barcode: {Barcode}", barcode);
            throw new ProveedorNoDisponibleException("La respuesta del proveedor externo no pudo interpretarse.", ex);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Error de red o del servidor externo (ej. sin conexión, timeout)
            _logger.LogError(ex, "Error communicating with Open Food Facts API for barcode: {Barcode}", barcode);
            throw new ProveedorNoDisponibleException("El catálogo externo de productos no está disponible.", ex);
        }
    }

    // Los textos en blanco que informa el proveedor se tratan como "no informado" (null)
    private static string? NormalizarTexto(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    // Las etiquetas del proveedor llegan como "en:milk" o "es:leche"; se quitan los
    // prefijos de idioma para mostrarlas al usuario y se unen en un texto legible.
    private static string? NormalizarLista(string[]? valores)
    {
        if (valores == null || valores.Length == 0)
        {
            return null;
        }

        var limpios = valores
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(LimpiarEtiqueta)
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return limpios.Count == 0 ? null : string.Join(", ", limpios);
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

    private static int? NormalizarNova(int? nova)
    {
        return nova is >= 1 and <= 4 ? nova : null;
    }

    // Clases internas para deserializar *solamente* los campos que nos interesan del JSON gigante del proveedor.
    // Esto evita acoplar nuestro sistema al contrato completo de Open Food Facts.
    private class OffProductResponse
    {
        [JsonPropertyName("product")]
        public OffProductData? Product { get; set; }
    }

    private class OffProductData
    {
        [JsonPropertyName("code")]
        public string? Code { get; set; }

        [JsonPropertyName("product_name")]
        public string? ProductName { get; set; }

        [JsonPropertyName("product_name_es")]
        public string? ProductNameEs { get; set; }

        [JsonPropertyName("brands")]
        public string? Brands { get; set; }

        [JsonPropertyName("image_front_url")]
        public string? ImageFrontUrl { get; set; }

        [JsonPropertyName("categories")]
        public string? Categories { get; set; }

        [JsonPropertyName("ingredients_text")]
        public string? IngredientsText { get; set; }

        [JsonPropertyName("ingredients_text_es")]
        public string? IngredientsTextEs { get; set; }

        [JsonPropertyName("allergens")]
        public string? Allergens { get; set; }

        [JsonPropertyName("allergens_tags")]
        public string[]? AllergensTags { get; set; }

        [JsonPropertyName("nutriscore_grade")]
        public string? NutriScore { get; set; }

        [JsonPropertyName("nova_group")]
        public int? NovaGroup { get; set; }
    }
}
