using System;
using System.ComponentModel.DataAnnotations;

namespace SmartPantry.Despensa;

public class ActualizarNotaDespensaItemDto
{
    // RF-14: nota privada del propietario.
    [StringLength(DespensaConsts.MaxNotaLength)]
    public string? Nota { get; set; }
}
