using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Events;

namespace Core.CrossCuttingConcerns.Logging;

public static class SerilogExtensions
{
    /// <summary>
    /// Serilog'u yapılandırmadan (<c>Serilog</c> bölümü) okur; bölüm yoksa konsol + günlük dönen dosya
    /// varsayılanını kullanır. Log klasörü <c>Logging:Directory</c> ile değiştirilebilir.
    /// </summary>
    public static IServiceCollection AddDefaultSerilog(
        this IServiceCollection services, IConfiguration configuration, string applicationName)
    {
        services.AddSerilog((_, logger) =>
        {
            logger
                .ReadFrom.Configuration(configuration)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", applicationName);

            if (!configuration.GetSection("Serilog:WriteTo").Exists())
            {
                var directory = configuration["Logging:Directory"] ?? "logs";
                logger
                    .MinimumLevel.Information()
                    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
                    .WriteTo.Console(formatProvider: System.Globalization.CultureInfo.InvariantCulture)
                    .WriteTo.File(
                        Path.Combine(directory, "log-.txt"),
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 30,
                        formatProvider: System.Globalization.CultureInfo.InvariantCulture);
            }
        });
        return services;
    }
}
