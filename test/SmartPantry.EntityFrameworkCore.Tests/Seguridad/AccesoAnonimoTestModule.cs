using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Authorization;
using Volo.Abp.Modularity;

namespace SmartPantry.Seguridad;

/// <summary>
/// Módulo de pruebas que restaura las implementaciones reales de autorización de ABP.
/// El módulo base de pruebas usa "siempre permitir" para simplificar los escenarios
/// funcionales; este módulo lo desactiva para poder comprobar el rechazo anónimo.
/// </summary>
[DependsOn(typeof(EntityFrameworkCore.SmartPantryEntityFrameworkCoreTestModule))]
public class AccesoAnonimoTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(
            ServiceDescriptor.Transient<IMethodInvocationAuthorizationService, MethodInvocationAuthorizationService>());
        context.Services.Replace(
            ServiceDescriptor.Transient<IAbpAuthorizationService, AbpAuthorizationService>());
    }
}
