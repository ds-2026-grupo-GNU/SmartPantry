using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.Seguridad;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace SmartPantry.Perfiles;

/// <summary>
/// RF-02: la foto se guarda en las ExtraProperties del IdentityUser del usuario
/// autenticado. Nunca se recibe un Id de usuario desde el cliente: siempre se
/// opera sobre CurrentUser, así nadie puede leer ni modificar la foto ajena.
/// </summary>
[Authorize(UsuarioAutenticadoRequirement.PolicyName)]
public class PerfilAppService : SmartPantryAppService, IPerfilAppService
{
    private readonly IIdentityUserRepository _usuarios;

    public PerfilAppService(IIdentityUserRepository usuarios)
    {
        _usuarios = usuarios;
    }

    public async Task<FotoPerfilDto> GetFotoAsync()
    {
        var usuario = await _usuarios.GetAsync(CurrentUser.GetId());

        return new FotoPerfilDto
        {
            FotoDataUrl = usuario.GetProperty<string?>(FotoPerfilConsts.NombrePropiedad)
        };
    }

    public async Task<FotoPerfilDto> UpdateFotoAsync(UpdateFotoPerfilDto input)
    {
        var foto = FotoPerfilValidador.Validar(input.FotoDataUrl);

        var usuario = await _usuarios.GetAsync(CurrentUser.GetId());
        usuario.SetProperty(FotoPerfilConsts.NombrePropiedad, foto);
        await _usuarios.UpdateAsync(usuario, autoSave: true);

        return new FotoPerfilDto { FotoDataUrl = foto };
    }

    public async Task RemoveFotoAsync()
    {
        var usuario = await _usuarios.GetAsync(CurrentUser.GetId());

        if (!usuario.HasProperty(FotoPerfilConsts.NombrePropiedad))
        {
            return;
        }

        usuario.RemoveProperty(FotoPerfilConsts.NombrePropiedad);
        await _usuarios.UpdateAsync(usuario, autoSave: true);
    }
}
