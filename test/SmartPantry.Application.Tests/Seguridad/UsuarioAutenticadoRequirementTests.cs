using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using NSubstitute;
using Shouldly;
using Volo.Abp.Users;
using Xunit;

namespace SmartPantry.Seguridad;

/// <summary>
/// Regla de acceso de los casos de uso propios: el requerimiento se satisface sólo
/// si ABP reconoce un usuario autenticado (Id en el token), sin importar si la
/// identidad de .NET tiene un esquema de autenticación.
/// </summary>
public class UsuarioAutenticadoRequirementTests
{
    [Fact]
    public async Task Deberia_Satisfacer_El_Requerimiento_Con_Usuario_Autenticado()
    {
        var contexto = await EvaluarAsync(autenticado: true);

        contexto.HasSucceeded.ShouldBeTrue();
    }

    [Fact]
    public async Task No_Deberia_Satisfacer_El_Requerimiento_Sin_Usuario_Autenticado()
    {
        var contexto = await EvaluarAsync(autenticado: false);

        contexto.HasSucceeded.ShouldBeFalse();
    }

    private static async Task<AuthorizationHandlerContext> EvaluarAsync(bool autenticado)
    {
        var usuario = Substitute.For<ICurrentUser>();
        usuario.IsAuthenticated.Returns(autenticado);

        var handler = new UsuarioAutenticadoRequirementHandler(usuario);
        var contexto = new AuthorizationHandlerContext(
            [new UsuarioAutenticadoRequirement()],
            new ClaimsPrincipal(new ClaimsIdentity()),
            resource: null);

        await handler.HandleAsync(contexto);

        return contexto;
    }
}
