using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.Preferencias;
using SmartPantry.Productos;
using SmartPantry.Seguridad;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.Despensa;

[Authorize(UsuarioAutenticadoRequirement.PolicyName)]
public class DespensaItemAppService : SmartPantryAppService, IDespensaItemAppService
{
    private readonly IRepository<DespensaItem, Guid> _itemRepository;
    private readonly IRepository<Producto, Guid> _productoRepository;
    private readonly IRepository<AdvertenciaVencimiento, Guid> _advertenciaRepository;
    private readonly IRepository<PreferenciaAlimentaria, Guid> _preferenciasRepository;

    public DespensaItemAppService(
        IRepository<DespensaItem, Guid> itemRepository,
        IRepository<Producto, Guid> productoRepository,
        IRepository<AdvertenciaVencimiento, Guid> advertenciaRepository,
        IRepository<PreferenciaAlimentaria, Guid> preferenciasRepository)
    {
        _itemRepository = itemRepository;
        _productoRepository = productoRepository;
        _advertenciaRepository = advertenciaRepository;
        _preferenciasRepository = preferenciasRepository;
    }

    public async Task<PagedResultDto<DespensaItemDto>> GetListAsync(PagedResultRequestDto input)
    {
        var usuarioId = CurrentUser.GetId();

        var items = await _itemRepository.GetQueryableAsync();
        var productos = await _productoRepository.GetQueryableAsync();
        var advertencias = await _advertenciaRepository.GetQueryableAsync();

        // Left join: un ítem cuyo producto no existe aparece igual, con NombreProducto = null (RF-09)
        var query =
            from item in items
            where item.PropietarioId == usuarioId
            join producto in productos on item.ProductoId equals producto.Id into productosDelItem
            from producto in productosDelItem.DefaultIfEmpty()
            join advertencia in advertencias on item.Id equals advertencia.DespensaItemId into advertenciasDelItem
            from advertencia in advertenciasDelItem.DefaultIfEmpty()
            orderby item.FechaVencimiento == null, item.FechaVencimiento
            select new DespensaItemDto
            {
                Id = item.Id,
                ProductoId = item.ProductoId,
                NombreProducto = producto != null ? producto.Nombre : null,
                Cantidad = item.Cantidad,
                Unidad = item.Unidad,
                FechaVencimiento = item.FechaVencimiento,
                Estado = item.Estado,
                Nota = item.Nota,
                AdvertenciaVencimiento =
                    advertencia != null && advertencia.Activa ? advertencia.Mensaje : null
            };

        var total = await AsyncExecuter.CountAsync(query);
        var pagina = await AsyncExecuter.ToListAsync(
            query.Skip(input.SkipCount).Take(input.MaxResultCount));

        var preferencias = await _preferenciasRepository.FirstOrDefaultAsync(
            x => x.UsuarioId == usuarioId);
        var diasUmbral = preferencias?.DiasUmbralVencimiento ?? DespensaConsts.DiasUmbralAvisoVencimiento;
        var hoy = DateTime.UtcNow.Date;

        // RF-12: se evalúan los productos de la página con una sola consulta adicional.
        var productosDeLaPagina = await ObtenerProductosAsync(pagina.Select(x => x.ProductoId));

        foreach (var dto in pagina)
        {
            var (estado, dias) = CalculadoraVencimiento.Calcular(dto.FechaVencimiento, hoy, diasUmbral);
            dto.EstadoVencimiento = estado;
            dto.DiasParaVencer = dias;

            if (productosDeLaPagina.TryGetValue(dto.ProductoId, out var producto))
            {
                AplicarEvaluacionPreferencias(dto, producto, preferencias);
            }
        }

        return new PagedResultDto<DespensaItemDto>(total, pagina);
    }

    public async Task<DespensaItemDto> CreateAsync(CreateDespensaItemDto input)
    {
        // El producto tiene que existir (404 si no)
        var producto = await _productoRepository.GetAsync(input.ProductoId);

        var item = new DespensaItem(
            GuidGenerator.Create(),
            CurrentUser.GetId(),   // el dueño sale del token, nunca del DTO
            input.ProductoId,
            input.Cantidad,
            input.Unidad,
            input.FechaVencimiento);

        await _itemRepository.InsertAsync(item, autoSave: true);

        return await ToDtoAsync(item, producto);
    }

    public async Task<DespensaItemDto> UpdateAsync(Guid id, UpdateDespensaItemDto input)
    {
        var item = await GetItemPropioAsync(id);

        item.ActualizarDatos(input.Cantidad, input.Unidad, input.FechaVencimiento);
        await _itemRepository.UpdateAsync(item, autoSave: true);

        return await ToDtoAsync(item, await GetProductoAsync(item.ProductoId));
    }

    public async Task<DespensaItemDto> MarcarConsumidoAsync(Guid id)
    {
        var item = await GetItemPropioAsync(id);

        // Regla de negocio 6: no se elimina, cambia de estado
        item.MarcarConsumido();
        await _itemRepository.UpdateAsync(item, autoSave: true);

        return await ToDtoAsync(item, await GetProductoAsync(item.ProductoId));
    }

    public async Task<DespensaItemDto> ActualizarNotaAsync(Guid id, ActualizarNotaDespensaItemDto input)
    {
        var item = await GetItemPropioAsync(id);

        item.ActualizarNota(input.Nota);
        await _itemRepository.UpdateAsync(item, autoSave: true);

        return await ToDtoAsync(item, await GetProductoAsync(item.ProductoId));
    }

    public async Task DeleteAsync(Guid id)
    {
        var item = await GetItemPropioAsync(id);

        // Se borra también su advertencia, para no dejarla huérfana para el worker
        await _advertenciaRepository.DeleteAsync(x => x.DespensaItemId == item.Id);
        await _itemRepository.DeleteAsync(item);
    }

    // Única regla de acceso: si el ítem no existe o es de otro usuario, responde 404.
    // Así no se revela si un Id ajeno existe, y todas las operaciones responden igual.
    private async Task<DespensaItem> GetItemPropioAsync(Guid id)
    {
        var item = await _itemRepository.FindAsync(id);

        if (item == null || item.PropietarioId != CurrentUser.GetId())
        {
            throw new EntityNotFoundException(typeof(DespensaItem), id);
        }

        return item;
    }

    private async Task<Producto?> GetProductoAsync(Guid productoId)
    {
        return await _productoRepository.FindAsync(productoId);
    }

    private async Task<Dictionary<Guid, Producto>> ObtenerProductosAsync(IEnumerable<Guid> productoIds)
    {
        var ids = productoIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, Producto>();
        }

        var productos = await _productoRepository.GetListAsync(x => ids.Contains(x.Id));
        return productos.ToDictionary(x => x.Id);
    }

    private async Task<DespensaItemDto> ToDtoAsync(DespensaItem item, Producto? producto)
    {
        var preferencias = await _preferenciasRepository.FirstOrDefaultAsync(
            x => x.UsuarioId == item.PropietarioId);

        var advertencia = await _advertenciaRepository.FirstOrDefaultAsync(
            x => x.DespensaItemId == item.Id);

        var dto = new DespensaItemDto
        {
            Id = item.Id,
            ProductoId = item.ProductoId,
            NombreProducto = producto?.Nombre,
            Cantidad = item.Cantidad,
            Unidad = item.Unidad,
            FechaVencimiento = item.FechaVencimiento,
            Estado = item.Estado,
            Nota = item.Nota,
            AdvertenciaVencimiento = advertencia is { Activa: true } ? advertencia.Mensaje : null
        };

        AplicarEvaluacionPreferencias(dto, producto, preferencias);

        var diasUmbral = preferencias?.DiasUmbralVencimiento ?? DespensaConsts.DiasUmbralAvisoVencimiento;
        var (estado, dias) = CalculadoraVencimiento.Calcular(item.FechaVencimiento, DateTime.UtcNow.Date, diasUmbral);
        dto.EstadoVencimiento = estado;
        dto.DiasParaVencer = dias;

        return dto;
    }

    // RF-12: la comparación usa el mismo evaluador reutilizable del dominio.
    private static void AplicarEvaluacionPreferencias(
        DespensaItemDto dto,
        Producto? producto,
        PreferenciaAlimentaria? preferencias)
    {
        if (producto == null || preferencias == null || !preferencias.TienePreferencias())
        {
            return;
        }

        var resultado = EvaluadorPreferencias.Evaluar(producto, preferencias);

        dto.EstadoPreferencias = resultado.Estado;
        dto.CoincidenciasPreferencias = resultado.Coincidencias;
        dto.MostrarAlertasPreferencias = preferencias.MostrarAlertas;
    }
}
