using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SmartPantry.IntegracionExterna;
using SmartPantry.Productos;
using SmartPantry.Seguridad;
using Volo.Abp;

namespace SmartPantry.CatalogoExterno;

[Authorize(UsuarioAutenticadoRequirement.PolicyName)]
public class CatalogoExternoAppService : SmartPantryAppService, ICatalogoExternoAppService
{
    private readonly IExternalProductCatalogClient _externalCatalogClient;
    private readonly IExternalProductSearchClient _externalSearchClient;
    private readonly IRegistradorLlamadasExternas _registrador;

    // El AppService no sabe nada de HTTP ni de Open Food Facts: sólo usa las
    // interfaces puente y traduce los resultados al contrato propio.
    public CatalogoExternoAppService(
        IExternalProductCatalogClient externalCatalogClient,
        IExternalProductSearchClient externalSearchClient,
        IRegistradorLlamadasExternas registrador)
    {
        _externalCatalogClient = externalCatalogClient;
        _externalSearchClient = externalSearchClient;
        _registrador = registrador;
    }

    public async Task<ProductoExternoDto> GetPorCodigoAsync(ConsultarProductoExternoDto input)
    {
        var codigo = input.CodigoBarras.Trim();
        var cronometro = Stopwatch.StartNew();

        try
        {
            var productoExterno = await _externalCatalogClient.GetByBarcodeAsync(codigo);

            if (productoExterno == null)
            {
                await RegistrarAsync(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.NoEncontrado, cronometro, codigo);
                return new ProductoExternoDto { Estado = EstadoConsultaProductoExterno.NoEncontrado };
            }

            productoExterno.CodigoBarras ??= codigo;
            await RegistrarAsync(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.Encontrado, cronometro, codigo);

            return Mapear(productoExterno, EstadoConsultaProductoExterno.Encontrado);
        }
        catch (ProveedorLimiteConsultasException)
        {
            // El proveedor respondió 429: se informa como estado, nunca como excepción.
            await RegistrarAsync(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.LimiteDeConsultas, cronometro, codigo);
            return new ProductoExternoDto { Estado = EstadoConsultaProductoExterno.LimiteDeConsultas };
        }
        catch (ProveedorNoDisponibleException)
        {
            // Error HTTP, timeout o respuesta ilegible.
            await RegistrarAsync(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.ProveedorNoDisponible, cronometro, codigo);
            return new ProductoExternoDto { Estado = EstadoConsultaProductoExterno.ProveedorNoDisponible };
        }
        catch (Exception ex)
        {
            // Cualquier error inesperado (por ejemplo, de la propia app) se reporta
            // como proveedor no disponible, pero sí se registra en las métricas.
            await RegistrarAsync(TipoLlamadaExterna.CodigoBarras, ResultadoLlamadaExterna.Error, cronometro, codigo);
            Logger.LogError(ex, "Error inesperado consultando el código de barras {Codigo}", codigo);
            return new ProductoExternoDto { Estado = EstadoConsultaProductoExterno.ProveedorNoDisponible };
        }
    }

    public async Task<ResultadoBusquedaExternaDto> BuscarPorTextoAsync(BuscarProductoExternoDto input)
    {
        var consulta = (input.Consulta ?? string.Empty).Trim();

        if (consulta.Length < ProductoConsts.MinConsultaTextoLength)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.ConsultaTextoInvalida)
                .WithData("Minimo", ProductoConsts.MinConsultaTextoLength);
        }

        var maxResultados = input.MaxResultados <= 0
            ? ProductoConsts.ResultadosBusquedaPorDefecto
            : Math.Min(input.MaxResultados, ProductoConsts.MaxResultadosBusqueda);
        var pagina = input.Pagina <= 0 ? 1 : input.Pagina;

        var cronometro = Stopwatch.StartNew();

        try
        {
            var busqueda = await _externalSearchClient.SearchAsync(consulta, pagina, maxResultados);
            var productos = busqueda.Productos;

            var estado = productos.Count == 0
                ? EstadoConsultaProductoExterno.NoEncontrado
                : EstadoConsultaProductoExterno.Encontrado;

            await RegistrarAsync(
                TipoLlamadaExterna.TextoLibre,
                estado == EstadoConsultaProductoExterno.Encontrado
                    ? ResultadoLlamadaExterna.Encontrado
                    : ResultadoLlamadaExterna.NoEncontrado,
                cronometro,
                consulta);

            return new ResultadoBusquedaExternaDto
            {
                Estado = estado,
                Consulta = consulta,
                Productos = productos.Select(x => Mapear(x, EstadoConsultaProductoExterno.Encontrado)).ToList(),
                Total = busqueda.Total,
                Pagina = pagina,
                TamanoPagina = maxResultados
            };
        }
        catch (ProveedorLimiteConsultasException)
        {
            await RegistrarAsync(TipoLlamadaExterna.TextoLibre, ResultadoLlamadaExterna.LimiteDeConsultas, cronometro, consulta);
            return new ResultadoBusquedaExternaDto
            {
                Estado = EstadoConsultaProductoExterno.LimiteDeConsultas,
                Consulta = consulta,
                Pagina = pagina,
                TamanoPagina = maxResultados
            };
        }
        catch (ProveedorNoDisponibleException)
        {
            await RegistrarAsync(TipoLlamadaExterna.TextoLibre, ResultadoLlamadaExterna.ProveedorNoDisponible, cronometro, consulta);
            return new ResultadoBusquedaExternaDto
            {
                Estado = EstadoConsultaProductoExterno.ProveedorNoDisponible,
                Consulta = consulta,
                Pagina = pagina,
                TamanoPagina = maxResultados
            };
        }
        catch (Exception ex)
        {
            await RegistrarAsync(TipoLlamadaExterna.TextoLibre, ResultadoLlamadaExterna.Error, cronometro, consulta);
            Logger.LogError(ex, "Error inesperado buscando productos por texto {Consulta}", consulta);
            return new ResultadoBusquedaExternaDto
            {
                Estado = EstadoConsultaProductoExterno.ProveedorNoDisponible,
                Consulta = consulta,
                Pagina = pagina,
                TamanoPagina = maxResultados
            };
        }
    }

    private Task RegistrarAsync(
        TipoLlamadaExterna tipo,
        ResultadoLlamadaExterna resultado,
        Stopwatch cronometro,
        string? operacion)
    {
        cronometro.Stop();
        return _registrador.RegistrarAsync(tipo, resultado, (int)cronometro.ElapsedMilliseconds, operacion);
    }

    private static ProductoExternoDto Mapear(ExternalProductDto producto, EstadoConsultaProductoExterno estado)
    {
        return new ProductoExternoDto
        {
            Estado = estado,
            CodigoBarras = producto.CodigoBarras,
            Nombre = producto.Nombre,
            Marca = producto.Marca,
            ImagenUrl = producto.ImagenUrl,
            Categorias = producto.Categorias,
            Ingredientes = producto.Ingredientes,
            Alergenos = producto.Alergenos,
            NutriScore = NormalizarNutriScore(producto.NutriScore),
            Nova = producto.Nova
        };
    }

    // Misma regla que el dominio (Producto): sólo una letra A-E es un grado válido;
    // otros valores del proveedor (ej. "unknown") quedan como no informado para que
    // el DTO externo nunca supere el largo permitido al guardar (RF-08/RF-09).
    private static string? NormalizarNutriScore(string? valor)
    {
        var limpio = valor?.Trim().ToLowerInvariant();

        return limpio is "a" or "b" or "c" or "d" or "e" ? limpio : null;
    }
}
