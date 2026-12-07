using System.Threading.Tasks;
using SmartPantry.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.PermissionManagement;

namespace SmartPantry.Data;

/// <summary>
/// HU-05: deja el permiso de métricas concedido al rol administrador de cada
/// inquilino/host. El seeder corre una vez por base de datos (host y cada tenant).
/// </summary>
public class SmartPantryPermissionDataSeederContributor : IDataSeedContributor, ITransientDependency
{
    private const string AdminRoleName = "admin";

    private readonly IPermissionManager _permissionManager;

    public SmartPantryPermissionDataSeederContributor(IPermissionManager permissionManager)
    {
        _permissionManager = permissionManager;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        await _permissionManager.SetForRoleAsync(
            AdminRoleName,
            SmartPantryPermissions.Metricas.Default,
            true);
    }
}
