using System;
using System.Collections.Generic;
using SmartPantry.Preferencias;
using Volo.Abp.Application.Dtos;

namespace SmartPantry.Despensa;

public class DespensaItemDto : EntityDto<Guid>
{
    public Guid ProductoId { get; set; }
    public string? NombreProducto { get; set; }
    public decimal? Cantidad { get; set; }
    public string? Unidad { get; set; }
    public DateTime? FechaVencimiento { get; set; }
    public EstadoItemDespensa Estado { get; set; }

    // RF-14: nota privada del propietario; sólo se devuelve en las operaciones propias.
    public string? Nota { get; set; }

    // RF-13 / RF-15: estado de vencimiento calculado para resaltar en la lista.
    public EstadoVencimientoItem EstadoVencimiento { get; set; }
    public int? DiasParaVencer { get; set; }

    // Mensaje de la advertencia activa del worker, si existe.
    public string? AdvertenciaVencimiento { get; set; }

    // RF-12: evaluación informativa del producto contra las preferencias del usuario.
    // Es nula cuando el usuario todavía no configuró preferencias.
    public EstadoEvaluacionPreferencias? EstadoPreferencias { get; set; }
    public IReadOnlyList<string> CoincidenciasPreferencias { get; set; } = [];
    public bool MostrarAlertasPreferencias { get; set; } = true;
}
