using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.Perfiles;

/// <summary>
/// RF-02: foto de perfil opcional del usuario actual. Nombre y correo se siguen
/// editando con el módulo Account de ABP (/account/manage).
/// </summary>
public interface IPerfilAppService : IApplicationService
{
    Task<FotoPerfilDto> GetFotoAsync();

    Task<FotoPerfilDto> UpdateFotoAsync(UpdateFotoPerfilDto input);

    Task RemoveFotoAsync();
}
