using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Users;

namespace SmartPantry.Seguridad;

/// <summary>
/// Política de acceso para los casos de uso propios: exige un usuario autenticado
/// (con Id de ABP en el token). Se aplica en el AppService, no sólo en el host,
/// para que ninguna llamada interna anónima pueda ejecutar la operación.
/// </summary>
public class UsuarioAutenticadoRequirement : IAuthorizationRequirement
{
    public const string PolicyName = "SmartPantry.UsuarioAutenticado";
}

public class UsuarioAutenticadoRequirementHandler
    : AuthorizationHandler<UsuarioAutenticadoRequirement>
{
    private readonly ICurrentUser _currentUser;

    public UsuarioAutenticadoRequirementHandler(ICurrentUser currentUser)
    {
        _currentUser = currentUser;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        UsuarioAutenticadoRequirement requirement)
    {
        // Se usa el usuario de ABP (Id del token) y no Identity.IsAuthenticated:
        // el arnés de pruebas construye identidades sin esquema de autenticación.
        if (_currentUser.IsAuthenticated)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
