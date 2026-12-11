using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.CatalogoExterno;
using SmartPantry.Despensa;
using SmartPantry.Perfiles;
using SmartPantry.Preferencias;
using SmartPantry.Productos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SmartPantry.Seguridad;

/// <summary>
/// RF-02/10/11/14: sin usuario autenticado los casos de uso propios no se ejecutan.
/// A diferencia del resto del arnés, este módulo usa la autorización real de ABP.
/// </summary>
public class AccesoAnonimo_Tests : SmartPantryTestBase<AccesoAnonimoTestModule>
{
    private readonly ICatalogoExternoAppService _catalogoExterno;
    private readonly IDespensaItemAppService _despensa;
    private readonly IProductoAppService _productos;
    private readonly IPreferenciaAlimentariaAppService _preferencias;
    private readonly IPerfilAppService _perfil;
    private readonly ICurrentPrincipalAccessor _principal;

    public AccesoAnonimo_Tests()
    {
        _catalogoExterno = GetRequiredService<ICatalogoExternoAppService>();
        _despensa = GetRequiredService<IDespensaItemAppService>();
        _productos = GetRequiredService<IProductoAppService>();
        _preferencias = GetRequiredService<IPreferenciaAlimentariaAppService>();
        _perfil = GetRequiredService<IPerfilAppService>();
        _principal = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    [Fact]
    public async Task No_Deberia_Listar_La_Despensa_Sin_Autenticacion()
    {
        using (Anonimo())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _despensa.GetListAsync(new PagedResultRequestDto()));
        }
    }

    [Fact]
    public async Task No_Deberia_Crear_Un_Item_En_La_Despensa_Sin_Autenticacion()
    {
        using (Anonimo())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _despensa.CreateAsync(new CreateDespensaItemDto
                {
                    ProductoId = Guid.NewGuid(),
                    Cantidad = 1
                }));
        }
    }

    [Fact]
    public async Task No_Deberia_Actualizar_Una_Nota_Sin_Autenticacion()
    {
        using (Anonimo())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _despensa.ActualizarNotaAsync(Guid.NewGuid(), new ActualizarNotaDespensaItemDto
                {
                    Nota = "intruso"
                }));
        }
    }

    [Fact]
    public async Task No_Deberia_Crear_Productos_Sin_Autenticacion()
    {
        using (Anonimo())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _productos.CreateAsync(new CreateProductoDto { Nombre = "Anónimo" }));
        }
    }

    [Fact]
    public async Task No_Deberia_Leer_Preferencias_Sin_Autenticacion()
    {
        using (Anonimo())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _preferencias.GetAsync());
        }
    }

    [Fact]
    public async Task No_Deberia_Leer_Ni_Modificar_La_Foto_De_Perfil_Sin_Autenticacion()
    {
        using (Anonimo())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => _perfil.GetFotoAsync());
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _perfil.UpdateFotoAsync(new UpdateFotoPerfilDto
                {
                    FotoDataUrl = "data:image/png;base64,iVBORw0KGgo="
                }));
            await Should.ThrowAsync<AbpAuthorizationException>(() => _perfil.RemoveFotoAsync());
        }
    }

    [Fact]
    public async Task No_Deberia_Consultar_Catalogo_Externo_Sin_Autenticacion()
    {
        using (Anonimo())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _catalogoExterno.GetPorCodigoAsync(new ConsultarProductoExternoDto
                {
                    CodigoBarras = "7791234567890"
                }));
        }
    }

    // El accessor de pruebas es de hilo/AsyncLocal: Change devuelve un alcance que restaura
    // el usuario autenticado al salir, así el resto de las pruebas no se ve afectado.
    private IDisposable Anonimo()
    {
        return _principal.Change(new ClaimsPrincipal(new ClaimsIdentity()));
    }
}
