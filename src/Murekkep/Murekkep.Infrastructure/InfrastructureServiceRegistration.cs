using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Infrastructure.Security;

namespace Murekkep.Infrastructure;

public static class InfrastructureServiceRegistration
{
    /// <summary>
    /// Dış dünya ile konuşan servisler. Faz 0: oturumdaki kullanıcı.
    /// Sonraki fazlarda: token, mail, dosya deposu, PDF, Hangfire işleri.
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        return services;
    }
}
