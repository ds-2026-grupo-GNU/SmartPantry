using Microsoft.AspNetCore.Authorization;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.Account;
using Volo.Abp.Identity;
using Volo.Abp.Mapperly;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Modularity;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.TenantManagement;
using SmartPantry.Seguridad;

namespace SmartPantry;

[DependsOn(
    typeof(SmartPantryDomainModule),
    typeof(SmartPantryApplicationContractsModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpFeatureManagementApplicationModule),
    typeof(AbpIdentityApplicationModule),
    typeof(AbpAccountApplicationModule),
    typeof(AbpTenantManagementApplicationModule),
    typeof(AbpSettingManagementApplicationModule)
    )]
public class SmartPantryApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Los AppServices propios usan esta política en lugar de un [Authorize] vacío:
        // así el interceptor de ABP también rechaza una llamada interna anónima,
        // no sólo el middleware HTTP del host.
        Configure<AuthorizationOptions>(options =>
        {
            options.AddPolicy(UsuarioAutenticadoRequirement.PolicyName, policy =>
            {
                policy.Requirements.Add(new UsuarioAutenticadoRequirement());
            });
        });

        context.Services.AddTransient<IAuthorizationHandler, UsuarioAutenticadoRequirementHandler>();
    }
}
