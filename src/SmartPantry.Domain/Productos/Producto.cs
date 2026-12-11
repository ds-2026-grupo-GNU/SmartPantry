using System;
using System.Text.RegularExpressions;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace SmartPantry.Productos;

public class Producto : FullAuditedAggregateRoot<Guid>
{
    public string Nombre { get; private set; }

    // Null cuando el producto no proviene de Open Food Facts o el proveedor no informó el código.
    public string? CodigoBarras { get; private set; }
    public string? Marca { get; private set; }
    public string? ImagenUrl { get; private set; }
    public string? Categorias { get; private set; }
    public string? Ingredientes { get; private set; }
    public string? Alergenos { get; private set; }
    public string? NutriScore { get; private set; }
    public int? Nova { get; private set; }
    public string? FuenteDatos { get; private set; }
    public DateTime? FechaConsulta { get; private set; }

    // Constructor vacío para Mapperly y EF Core
    protected Producto()
    {
    }

    // Constructor mínimo: mantiene el recorrido de TP05/TP06.
    public Producto(Guid id, string nombre) : base(id)
    {
        SetNombre(nombre);
    }

    // Alta manual con código de barras opcional (RF-08). El producto no proviene del
    // catálogo externo, por eso la fuente de datos queda marcada como carga manual.
    public Producto(Guid id, string nombre, string? codigoBarras) : base(id)
    {
        SetNombre(nombre);

        if (!string.IsNullOrWhiteSpace(codigoBarras))
        {
            EstablecerCodigoBarras(codigoBarras);
            FuenteDatos = ProductoConsts.FuenteCargaManual;
        }
    }

    public void SetNombre(string nombre)
    {
        var nombreNormalizado = LimpiarTexto(nombre);

        Nombre = Check.NotNullOrWhiteSpace(nombreNormalizado, nameof(nombre));
        Check.Length(Nombre, nameof(nombre), ProductoConsts.MaxNombreLength);
    }

    /// <summary>
    /// Copia los datos disponibles del proveedor externo. Los campos no informados
    /// quedan en null: no se inventan valores (RF-09).
    /// </summary>
    public void ActualizarDesdeExterno(
        string codigoBarras,
        string nombre,
        string? marca,
        string? imagenUrl,
        string? categorias,
        string? ingredientes,
        string? alergenos,
        string? nutriScore,
        int? nova,
        DateTime fechaConsulta)
    {
        EstablecerCodigoBarras(codigoBarras);
        SetNombre(nombre);

        Marca = LimpiarYLimitar(marca, ProductoConsts.MaxMarcaLength);
        ImagenUrl = LimpiarYLimitar(imagenUrl, ProductoConsts.MaxImagenUrlLength);
        Categorias = LimpiarYLimitar(categorias, ProductoConsts.MaxCategoriasLength);
        Ingredientes = LimpiarYLimitar(ingredientes, ProductoConsts.MaxIngredientesLength);
        Alergenos = LimpiarYLimitar(alergenos, ProductoConsts.MaxAlergenosLength);
        NutriScore = NormalizarNutriScore(nutriScore);

        if (nova.HasValue && (nova < 1 || nova > 4))
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.NovaInvalido)
                .WithData("Nova", nova.Value);
        }

        Nova = nova;
        FuenteDatos = ProductoConsts.FuenteOpenFoodFacts;
        FechaConsulta = fechaConsulta;
    }

    /// <summary>
    /// Permite corregir manualmente los datos descriptivos de un producto ya guardado.
    /// El código de barras no se modifica por esta vía: identifica al producto externo.
    /// </summary>
    public void ActualizarDatosManuales(
        string nombre,
        string? marca,
        string? categorias,
        string? ingredientes,
        string? alergenos,
        string? nutriScore,
        int? nova)
    {
        SetNombre(nombre);
        Marca = LimpiarYLimitar(marca, ProductoConsts.MaxMarcaLength);
        Categorias = LimpiarYLimitar(categorias, ProductoConsts.MaxCategoriasLength);
        Ingredientes = LimpiarYLimitar(ingredientes, ProductoConsts.MaxIngredientesLength);
        Alergenos = LimpiarYLimitar(alergenos, ProductoConsts.MaxAlergenosLength);
        NutriScore = NormalizarNutriScore(nutriScore);

        if (nova.HasValue && (nova < 1 || nova > 4))
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.NovaInvalido)
                .WithData("Nova", nova.Value);
        }

        Nova = nova;
    }

    private void EstablecerCodigoBarras(string codigoBarras)
    {
        var normalizado = LimpiarTexto(codigoBarras)
            ?? throw new BusinessException(SmartPantryDomainErrorCodes.CodigoBarrasRequerido);

        if (!Regex.IsMatch(normalizado, ProductoConsts.CodigoBarrasRegex))
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.CodigoBarrasInvalido)
                .WithData("CodigoBarras", normalizado);
        }

        CodigoBarras = normalizado;
    }

    // Nutri-Score válido: una sola letra A-E. Cualquier otro valor que informe el
    // proveedor (ej. "unknown" en Open Food Facts) se trata como no informado:
    // queda en null, no se inventa un grado (RF-09).
    private static string? NormalizarNutriScore(string? valor)
    {
        var limpio = LimpiarTexto(valor)?.ToLowerInvariant();

        return limpio is "a" or "b" or "c" or "d" or "e" ? limpio : null;
    }

    private static string? LimpiarTexto(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    private static string? LimpiarYLimitar(string? valor, int maxLength)
    {
        var limpio = LimpiarTexto(valor);
        if (limpio == null)
        {
            return null;
        }

        Check.Length(limpio, "valor", maxLength);
        return limpio;
    }
}
