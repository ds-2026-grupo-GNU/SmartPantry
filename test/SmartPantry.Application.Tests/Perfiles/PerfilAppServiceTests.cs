using System;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SmartPantry.Application.Tests.TestSupport;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Xunit;

namespace SmartPantry.Perfiles;

/// <summary>
/// Pruebas unitarias de RF-02 (foto de perfil): repositorio de usuarios falso, sin base de datos.
/// </summary>
public class PerfilAppServiceTests
{
    private const string PngValido = "data:image/png;base64,iVBORw0KGgoAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

    private readonly IIdentityUserRepository _usuarios = Substitute.For<IIdentityUserRepository>();
    private readonly Guid _usuarioId = Guid.NewGuid();
    private readonly IdentityUser _usuario;
    private readonly IdentityUser _otroUsuario;
    private readonly PerfilAppService _appService;

    public PerfilAppServiceTests()
    {
        _usuario = new IdentityUser(_usuarioId, "ana", "ana@test.com");
        _otroUsuario = new IdentityUser(Guid.NewGuid(), "beto", "beto@test.com");
        _otroUsuario.SetProperty(FotoPerfilConsts.NombrePropiedad, PngValido);

        _usuarios.GetAsync(_usuarioId, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(_usuario));
        _usuarios.GetAsync(_otroUsuario.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(_otroUsuario));
        _usuarios.UpdateAsync(Arg.Any<IdentityUser>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(ci.Arg<IdentityUser>()));

        _appService = new PerfilAppService(_usuarios);
        PruebasUnitariasHelper.ConfigurarAppService(
            _appService,
            PruebasUnitariasHelper.CrearUsuario(_usuarioId));
    }

    [Fact]
    public async Task Deberia_Devolver_Null_Si_El_Usuario_No_Tiene_Foto()
    {
        var resultado = await _appService.GetFotoAsync();

        resultado.FotoDataUrl.ShouldBeNull();
    }

    [Fact]
    public async Task Deberia_Leer_Solo_La_Foto_Del_Usuario_Actual()
    {
        _usuario.SetProperty(FotoPerfilConsts.NombrePropiedad, PngValido);

        var resultado = await _appService.GetFotoAsync();

        resultado.FotoDataUrl.ShouldBe(PngValido);
        await _usuarios.Received(1).GetAsync(_usuarioId, Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await _usuarios.DidNotReceive().GetAsync(_otroUsuario.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Deberia_Guardar_Una_Foto_Valida_En_Las_ExtraProperties()
    {
        var resultado = await _appService.UpdateFotoAsync(new UpdateFotoPerfilDto { FotoDataUrl = PngValido });

        resultado.FotoDataUrl.ShouldBe(PngValido);
        _usuario.GetProperty<string>(FotoPerfilConsts.NombrePropiedad).ShouldBe(PngValido);
        await _usuarios.Received(1).UpdateAsync(_usuario, true, Arg.Any<CancellationToken>());
        _otroUsuario.GetProperty<string>(FotoPerfilConsts.NombrePropiedad).ShouldBe(PngValido);
        await _usuarios.DidNotReceive().UpdateAsync(_otroUsuario, Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("data:image/gif;base64,R0lGODlhAQABAAAAACw=")]
    [InlineData("data:image/png;base64,/9j/4AAAAAAAAAAAAAAA")]
    [InlineData("hola")]
    public async Task Deberia_Rechazar_Un_Tipo_Invalido_Sin_Tocar_El_Usuario(string dataUrl)
    {
        var ex = await Should.ThrowAsync<BusinessException>(() =>
            _appService.UpdateFotoAsync(new UpdateFotoPerfilDto { FotoDataUrl = dataUrl }));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.FotoPerfilFormatoInvalido);
        _usuario.HasProperty(FotoPerfilConsts.NombrePropiedad).ShouldBeFalse();
        await _usuarios.DidNotReceive().UpdateAsync(Arg.Any<IdentityUser>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Deberia_Rechazar_Una_Foto_Demasiado_Grande()
    {
        var bytes = new byte[FotoPerfilConsts.MaxBytes + 1];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(bytes, 0);
        var dataUrl = "data:image/png;base64," + Convert.ToBase64String(bytes);

        var ex = await Should.ThrowAsync<BusinessException>(() =>
            _appService.UpdateFotoAsync(new UpdateFotoPerfilDto { FotoDataUrl = dataUrl }));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.FotoPerfilDemasiadoGrande);
        await _usuarios.DidNotReceive().UpdateAsync(Arg.Any<IdentityUser>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Deberia_Quitar_La_Foto_Del_Usuario_Actual()
    {
        _usuario.SetProperty(FotoPerfilConsts.NombrePropiedad, PngValido);

        await _appService.RemoveFotoAsync();

        _usuario.HasProperty(FotoPerfilConsts.NombrePropiedad).ShouldBeFalse();
        _otroUsuario.HasProperty(FotoPerfilConsts.NombrePropiedad).ShouldBeTrue();
        await _usuarios.Received(1).UpdateAsync(_usuario, true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Quitar_Sin_Foto_No_Persiste_Cambios()
    {
        await _appService.RemoveFotoAsync();

        await _usuarios.DidNotReceive().UpdateAsync(Arg.Any<IdentityUser>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }
}
