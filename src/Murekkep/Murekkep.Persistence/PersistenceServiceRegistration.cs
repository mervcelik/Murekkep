using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.Persistence.Contexts;
using Murekkep.Persistence.Interceptors;

namespace Murekkep.Persistence;

public static class PersistenceServiceRegistration
{
    public const string ConnectionStringName = "Default";

    /// <summary>
    /// Veritabanı bağlamı ve repository'ler. Bağlantı cümlesi ortam değişkeninden:
    /// <c>ConnectionStrings__Default</c>.
    /// </summary>
    public static IServiceCollection AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"'{ConnectionStringName}' bağlantı cümlesi tanımlı değil. ConnectionStrings__{ConnectionStringName} ortam değişkenini ayarlayın.");
        }

        services.AddScoped<AuditInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            // Not: EnableRetryOnFailure kullanılmaz — yeniden deneme stratejisi TransactionScope
            // (ITransactionalRequest) ile birlikte çalışmaz ve hata fırlatır.
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
            options.AddInterceptors(sp.GetRequiredService<AuditInterceptor>());
        });

        return services;
    }
}
