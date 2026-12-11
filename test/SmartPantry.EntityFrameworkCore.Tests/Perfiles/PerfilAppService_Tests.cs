using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;
using Xunit;

namespace SmartPantry.Perfiles;

/// <summary>
/// RF-02 de punta a punta contra la base de pruebas: la foto queda persistida en
/// AbpUsers.ExtraProperties y cada usuario sólo ve y modifica la suya.
/// </summary>
public class PerfilAppService_Tests : SmartPantryEntityFrameworkCoreTestBase
{
    private const string PngValido = "data:image/png;base64,iVBORw0KGgoAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";
    private const string JpegValido = "data:image/jpeg;base64,/9j/4AAAAAAAAAAAAAAA";

    private readonly IPerfilAppService _appService;
    private readonly IIdentityUserRepository _usuarios;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentPrincipalAccessor _principal;

    public PerfilAppService_Tests()
    {
        _appService = GetRequiredService<IPerfilAppService>();
        _usuarios = GetRequiredService<IIdentityUserRepository>();
        _currentUser = GetRequiredService<ICurrentUser>();
        _principal = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    [Fact]
    public async Task Deberia_Persistir_La_Foto_Y_Recuperarla_En_Otra_Unidad_De_Trabajo()
    {
        await AsegurarUsuarioAsync(_currentUser.GetId(), "actual");

        await _appService.UpdateFotoAsync(new UpdateFotoPerfilDto { FotoDataUrl = PngValido });

        // Lectura "fresca" desde la base, como al recargar la página.
        var foto = await WithUnitOfWorkAsync(() => _appService.GetFotoAsync());
        foto.FotoDataUrl.ShouldBe(PngValido);

        var guardada = await WithUnitOfWorkAsync(async () =>
            (await _usuarios.GetAsync(_currentUser.GetId()))
                .GetProperty<string>(FotoPerfilConsts.NombrePropiedad));
        guardada.ShouldBe(PngValido);
    }

    [Fact]
    public async Task Deberia_Quitar_La_Foto_Persistida()
    {
        await AsegurarUsuarioAsync(_currentUser.GetId(), "actual");
        await _appService.UpdateFotoAsync(new UpdateFotoPerfilDto { FotoDataUrl = PngValido });

        await _appService.RemoveFotoAsync();

        var foto = await WithUnitOfWorkAsync(() => _appService.GetFotoAsync());
        foto.FotoDataUrl.ShouldBeNull();
    }

    [Fact]
    public async Task Un_Usuario_No_Ve_Ni_Modifica_La_Foto_De_Otro()
    {
        var otroId = Guid.NewGuid();
        await AsegurarUsuarioAsync(_currentUser.GetId(), "actual");
        await AsegurarUsuarioAsync(otroId, "otro");

        await _appService.UpdateFotoAsync(new UpdateFotoPerfilDto { FotoDataUrl = PngValido });

        using (ComoUsuario(otroId))
        {
            (await _appService.GetFotoAsync()).FotoDataUrl.ShouldBeNull();
            await _appService.UpdateFotoAsync(new UpdateFotoPerfilDto { FotoDataUrl = JpegValido });
            await _appService.RemoveFotoAsync();
        }

        var propia = await WithUnitOfWorkAsync(() => _appService.GetFotoAsync());
        propia.FotoDataUrl.ShouldBe(PngValido);
    }

    [Fact]
    public async Task Deberia_Rechazar_Una_Foto_Invalida_Sin_Persistir()
    {
        await AsegurarUsuarioAsync(_currentUser.GetId(), "actual");
        await _appService.RemoveFotoAsync();

        var ex = await Should.ThrowAsync<BusinessException>(() =>
            _appService.UpdateFotoAsync(new UpdateFotoPerfilDto
            {
                FotoDataUrl = "data:image/gif;base64,R0lGODlhAQABAAAAACw="
            }));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.FotoPerfilFormatoInvalido);
        (await WithUnitOfWorkAsync(() => _appService.GetFotoAsync())).FotoDataUrl.ShouldBeNull();
    }

    private async Task AsegurarUsuarioAsync(Guid id, string nombre)
    {
        await WithUnitOfWorkAsync(async () =>
        {
            if (await _usuarios.FindAsync(id) == null)
            {
                await _usuarios.InsertAsync(
                    new IdentityUser(id, $"{nombre}-{id:N}", $"{nombre}-{id:N}@test.com"),
                    autoSave: true);
            }
        });
    }

    private IDisposable ComoUsuario(Guid id)
    {
        return _principal.Change(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(AbpClaimTypes.UserId, id.ToString())],
            "Test")));
    }
}
