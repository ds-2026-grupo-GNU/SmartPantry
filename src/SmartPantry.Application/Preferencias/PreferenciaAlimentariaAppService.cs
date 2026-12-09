using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.Productos;
using SmartPantry.Seguridad;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.Preferencias;

[Authorize(UsuarioAutenticadoRequirement.PolicyName)]
public class PreferenciaAlimentariaAppService : SmartPantryAppService, IPreferenciaAlimentariaAppService
{
    private readonly IRepository<PreferenciaAlimentaria, Guid> _preferenciasRepository;
    private readonly IRepository<Producto, Guid> _productosRepository;

    public PreferenciaAlimentariaAppService(
        IRepository<PreferenciaAlimentaria, Guid> preferenciasRepository,
        IRepository<Producto, Guid> productosRepository)
    {
        _preferenciasRepository = preferenciasRepository;
        _productosRepository = productosRepository;
    }

    public async Task<PreferenciaAlimentariaDto> GetAsync()
    {
        var preferencias = await _preferenciasRepository.FirstOrDefaultAsync(
            x => x.UsuarioId == CurrentUser.GetId());

        return preferencias == null
            ? new PreferenciaAlimentariaDto
            {
                Alergenos = [],
                Ingredientes = [],
                MostrarAlertas = true,
                DiasUmbralVencimiento = PreferenciaAlimentariaConsts.DiasUmbralVencimientoPorDefecto,
                TienePreferencias = false
            }
            : Map(preferencias);
    }

    public async Task<PreferenciaAlimentariaDto> UpdateAsync(ActualizarPreferenciaAlimentariaDto input)
    {
        var usuarioId = CurrentUser.GetId();
        var preferencias = await _preferenciasRepository.FirstOrDefaultAsync(x => x.UsuarioId == usuarioId);

        if (preferencias == null)
        {
            preferencias = new PreferenciaAlimentaria(GuidGenerator.Create(), usuarioId);
            preferencias.Actualizar(
                input.Alergenos,
                input.Ingredientes,
                input.MostrarAlertas,
                input.DiasUmbralVencimiento);

            await _preferenciasRepository.InsertAsync(preferencias, autoSave: true);
        }
        else
        {
            preferencias.Actualizar(
                input.Alergenos,
                input.Ingredientes,
                input.MostrarAlertas,
                input.DiasUmbralVencimiento);

            await _preferenciasRepository.UpdateAsync(preferencias, autoSave: true);
        }

        return Map(preferencias);
    }

    public async Task<EvaluacionProductoDto> EvaluarProductoAsync(Guid productoId)
    {
        var producto = await _productosRepository.FindAsync(productoId)
            ?? throw new EntityNotFoundException(typeof(Producto), productoId);

        var preferencias = await _preferenciasRepository.FirstOrDefaultAsync(
            x => x.UsuarioId == CurrentUser.GetId());

        var resultado = EvaluadorPreferencias.Evaluar(producto, preferencias);

        return MapEvaluacion(producto.Id, resultado, preferencias);
    }

    public async Task<EvaluacionProductoDto> EvaluarProductoExternoAsync(EvaluarProductoExternoDto input)
    {
        var preferencias = await _preferenciasRepository.FirstOrDefaultAsync(
            x => x.UsuarioId == CurrentUser.GetId());

        var resultado = EvaluadorPreferencias.Evaluar(
            input.Alergenos,
            input.Ingredientes,
            preferencias?.ObtenerAlergenos(),
            preferencias?.ObtenerIngredientes());

        return MapEvaluacion(null, resultado, preferencias);
    }

    private static EvaluacionProductoDto MapEvaluacion(
        Guid? productoId,
        ResultadoEvaluacionPreferencias resultado,
        PreferenciaAlimentaria? preferencias)
    {
        return new EvaluacionProductoDto
        {
            ProductoId = productoId ?? Guid.Empty,
            Estado = resultado.Estado,
            Coincidencias = resultado.Coincidencias,
            MostrarAlertas = preferencias?.MostrarAlertas ?? true
        };
    }

    private static PreferenciaAlimentariaDto Map(PreferenciaAlimentaria preferencias)
    {
        return new PreferenciaAlimentariaDto
        {
            Alergenos = preferencias.ObtenerAlergenos().ToList(),
            Ingredientes = preferencias.ObtenerIngredientes().ToList(),
            MostrarAlertas = preferencias.MostrarAlertas,
            DiasUmbralVencimiento = preferencias.DiasUmbralVencimiento,
            TienePreferencias = preferencias.TienePreferencias()
        };
    }
}
