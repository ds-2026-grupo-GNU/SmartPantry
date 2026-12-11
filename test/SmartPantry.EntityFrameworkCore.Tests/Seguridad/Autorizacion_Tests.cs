using System;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using SmartPantry.CatalogoExterno;
using SmartPantry.Despensa;
using SmartPantry.IntegracionExterna;
using SmartPantry.Perfiles;
using SmartPantry.Permissions;
using SmartPantry.Preferencias;
using SmartPantry.Productos;
using Xunit;

namespace SmartPantry.Seguridad;

/// <summary>
/// Contrato de acceso: los casos de uso propios exigen un usuario autenticado y
/// las métricas exigen el permiso de administración. Así una llamada anónima
/// no puede leer ni modificar despensa, notas, preferencias, perfil ni productos.
/// </summary>
public class Autorizacion_Tests
{
    [Theory]
    [InlineData(typeof(CatalogoExternoAppService))]
    [InlineData(typeof(DespensaItemAppService))]
    [InlineData(typeof(PerfilAppService))]
    [InlineData(typeof(PreferenciaAlimentariaAppService))]
    [InlineData(typeof(ProductoAppService))]
    public void Los_AppServices_Propios_Exigen_Autenticacion(Type tipo)
    {
        var atributo = tipo.GetCustomAttribute<AuthorizeAttribute>();

        atributo.ShouldNotBeNull();
        atributo!.Policy.ShouldBe(UsuarioAutenticadoRequirement.PolicyName);
        atributo.Roles.ShouldBeNullOrEmpty();
    }

    [Fact]
    public void Las_Metricas_Exigen_El_Permiso_De_Administracion()
    {
        var atributo = typeof(MetricasIntegracionAppService)
            .GetCustomAttribute<AuthorizeAttribute>();

        atributo.ShouldNotBeNull();
        atributo!.Policy.ShouldBe(SmartPantryPermissions.Metricas.Default);
    }
}
