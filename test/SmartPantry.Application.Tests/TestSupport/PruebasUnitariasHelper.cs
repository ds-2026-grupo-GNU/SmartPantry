using System;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Users;

namespace SmartPantry.Application.Tests.TestSupport;

/// <summary>
/// Utilidades para probar AppServices como unidades: se instancian directamente y
/// se les inyectan repositorios falsos. El proveedor de servicios solo resuelve las
/// dependencias transversales de ABP (usuario actual, generador de Ids, mapper y ejecutor LINQ).
/// </summary>
public static class PruebasUnitariasHelper
{
    /// <summary>
    /// Ejecutor de consultas que resuelve LINQ-to-Objects de forma sincrónica.
    /// Evita depender de una base de datos real en las pruebas unitarias.
    /// </summary>
    public static IAsyncQueryableExecuter CrearEjecutor()
        => new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());

    public static ICurrentUser CrearUsuario(Guid usuarioId)
    {
        var usuario = Substitute.For<ICurrentUser>();
        usuario.Id.Returns(usuarioId);
        usuario.IsAuthenticated.Returns(true);
        return usuario;
    }

    public static IServiceProvider CrearProveedor(
        ICurrentUser usuario,
        IAsyncQueryableExecuter? ejecutor = null,
        IObjectMapper? mapper = null,
        IGuidGenerator? guidGenerator = null)
    {
        var servicios = new ServiceCollection();
        servicios.AddSingleton(usuario);
        servicios.AddSingleton<IGuidGenerator>(guidGenerator ?? SimpleGuidGenerator.Instance);

        if (ejecutor != null)
        {
            servicios.AddSingleton(ejecutor);
        }

        if (mapper != null)
        {
            servicios.AddSingleton(mapper);
        }

        return servicios.BuildServiceProvider();
    }

    public static void ConfigurarAppService(
        Volo.Abp.Application.Services.ApplicationService servicio,
        ICurrentUser usuario,
        IAsyncQueryableExecuter? ejecutor = null,
        IObjectMapper? mapper = null,
        IGuidGenerator? guidGenerator = null)
    {
        servicio.LazyServiceProvider = new AbpLazyServiceProvider(
            CrearProveedor(usuario, ejecutor, mapper, guidGenerator));
    }
}
