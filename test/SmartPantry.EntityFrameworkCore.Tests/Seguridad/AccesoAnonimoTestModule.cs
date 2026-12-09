using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartPantry.CatalogoExterno;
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

        // El arnés EF Core no incluye los clientes HTTP de HttpApi.Host; los dobles permiten
        // resolver CatalogoExternoAppService para verificar que también rechaza llamadas anónimas.
        context.Services.TryAddSingleton<IExternalProductCatalogClient, StubCatalogClient>();
        context.Services.TryAddSingleton<IExternalProductSearchClient, StubSearchClient>();
    }

    private sealed class StubCatalogClient : IExternalProductCatalogClient
    {
        public Task<ExternalProductDto?> GetByBarcodeAsync(string barcode) =>
            Task.FromResult<ExternalProductDto?>(null);
    }

    private sealed class StubSearchClient : IExternalProductSearchClient
    {
        public Task<ExternalProductSearchResult> SearchAsync(
            string query,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new ExternalProductSearchResult());
    }
}
