using System.Reflection;
using Core.Application.Pipelines;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Murekkep.Application;

public static class ApplicationServiceRegistration
{
    /// <summary>
    /// MediatR (pipeline'larla), FluentValidation ve AutoMapper kaydı.
    /// Lisans anahtarları ortam değişkeninden okunur: <c>Licenses__MediatR</c>, <c>Licenses__AutoMapper</c> (K-017).
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.LicenseKey = configuration["Licenses:MediatR"];
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddCorePipelines();
        });

        services.AddAutoMapper(cfg => cfg.LicenseKey = configuration["Licenses:AutoMapper"], assembly);
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // Caching pipeline'ı için. Tek sunucuda bellek yeterli; ileride Redis ile değiştirilebilir.
        services.AddDistributedMemoryCache();
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
