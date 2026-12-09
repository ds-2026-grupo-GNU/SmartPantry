using System;
using System.Collections.Generic;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace SmartPantry.Preferencias;

/// <summary>
/// Preferencias alimentarias de un usuario: alérgenos e ingredientes a vigilar,
/// visibilidad de alertas y umbral de vencimiento. Cada usuario tiene a lo sumo una.
/// </summary>
public class PreferenciaAlimentaria : AuditedAggregateRoot<Guid>
{
    public Guid UsuarioId { get; private set; }

    // Listas normalizadas separadas por coma. Null/empty significa "sin preferencias".
    public string? Alergenos { get; private set; }
    public string? Ingredientes { get; private set; }

    // RF-03: opción para mostrar alertas en pantalla.
    public bool MostrarAlertas { get; private set; }

    // RF-13: umbral en días configurable por usuario.
    public int DiasUmbralVencimiento { get; private set; }

    protected PreferenciaAlimentaria()
    {
    }

    public PreferenciaAlimentaria(Guid id, Guid usuarioId) : base(id)
    {
        RequiereUsuario(usuarioId);
        UsuarioId = usuarioId;
        MostrarAlertas = true;
        DiasUmbralVencimiento = PreferenciaAlimentariaConsts.DiasUmbralVencimientoPorDefecto;
    }

    public void Actualizar(
        IEnumerable<string>? alergenos,
        IEnumerable<string>? ingredientes,
        bool mostrarAlertas,
        int diasUmbralVencimiento)
    {
        var alergenosLimpios = TerminosPreferencia.Limpiar(alergenos, PreferenciaAlimentariaConsts.MaxAlergenosLength);
        var ingredientesLimpios = TerminosPreferencia.Limpiar(ingredientes, PreferenciaAlimentariaConsts.MaxIngredientesLength);

        if (diasUmbralVencimiento < PreferenciaAlimentariaConsts.MinDiasUmbralVencimiento ||
            diasUmbralVencimiento > PreferenciaAlimentariaConsts.MaxDiasUmbralVencimiento)
        {
            throw new ArgumentOutOfRangeException(
                nameof(diasUmbralVencimiento),
                $"El umbral debe estar entre {PreferenciaAlimentariaConsts.MinDiasUmbralVencimiento} y {PreferenciaAlimentariaConsts.MaxDiasUmbralVencimiento} días.");
        }

        Alergenos = TerminosPreferencia.Unir(alergenosLimpios);
        Ingredientes = TerminosPreferencia.Unir(ingredientesLimpios);
        MostrarAlertas = mostrarAlertas;
        DiasUmbralVencimiento = diasUmbralVencimiento;
    }

    public IReadOnlyList<string> ObtenerAlergenos() => TerminosPreferencia.Separar(Alergenos);

    public IReadOnlyList<string> ObtenerIngredientes() => TerminosPreferencia.Separar(Ingredientes);

    public bool TienePreferencias() => ObtenerAlergenos().Count > 0 || ObtenerIngredientes().Count > 0;

    private static void RequiereUsuario(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.PreferenciaUsuarioRequerido);
        }
    }
}
