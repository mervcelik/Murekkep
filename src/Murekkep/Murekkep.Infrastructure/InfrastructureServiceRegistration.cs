using Core.Mailing;
using Core.Security.JWT;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Infrastructure.Email;
using Murekkep.Infrastructure.Security;
using Murekkep.Infrastructure.Jobs;
using Murekkep.Infrastructure.Pdf;
using Murekkep.Infrastructure.Storage;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;

namespace Murekkep.Infrastructure;

public static class InfrastructureServiceRegistration
{
    /// <summary>Dış dünya ile konuşan servisler: oturumdaki kullanıcı, token, oturum doğrulama, sistem maili.</summary>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddMemoryCache();

        services.AddScoped<JobTenantContext>();
        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<CurrentUser>());
        services.AddScoped<IRequestInfo>(sp => sp.GetRequiredService<CurrentUser>());

        services.AddSingleton<ITokenHelper>(sp =>
            new JwtHelper(sp.GetRequiredService<IOptions<TokenOptions>>().Value, sp.GetRequiredService<TimeProvider>()));
        services.AddScoped<IAccessTokenService, AccessTokenService>();
        services.AddScoped<ISessionValidator, SessionValidator>();

        services.Configure<SystemMailOptions>(configuration.GetSection(SystemMailOptions.SectionName));
        services.Configure<AppUrlOptions>(configuration.GetSection(AppUrlOptions.SectionName));
        services.AddSingleton<IMailService, MailKitMailService>();
        services.AddScoped<ISystemMailSender, SystemMailSender>();
        services.Configure<CompanyMailOptions>(configuration.GetSection(CompanyMailOptions.SectionName));
        services.AddScoped<ICompanyMailSender, CompanyMailSender>();
        services.AddSingleton<IHtmlSanitizer, MailHtmlSanitizer>();
        AddDataProtection(services, configuration);

        services.Configure<FileStorageOptions>(configuration.GetSection(FileStorageOptions.SectionName));
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<IStatementPdfRenderer, StatementPdfRenderer>();
        services.AddSingleton<IExcelReportWriter, Excel.ExcelReportWriter>();
        services.AddSingleton<ICariExcelFile, Excel.CariExcelFile>();

        AddBackgroundJobs(services, configuration);

        return services;
    }

    /// <summary>
    /// SMTP şifreleri için Data Protection (02-MIMARI.md §10). Anahtarlar kalıcı klasörde: yeniden başlatmada ve
    /// birden fazla sunucuda aynı anahtarlar kullanılmalı, klasör dosya deposuyla birlikte yedeklenir.
    /// </summary>
    private static void AddDataProtection(IServiceCollection services, IConfiguration configuration)
    {
        var keysPath = configuration[$"{DataProtectionKeyOptions.SectionName}:KeysPath"];
        if (string.IsNullOrWhiteSpace(keysPath))
        {
            var storageRoot = configuration[$"{FileStorageOptions.SectionName}:RootPath"] ?? new FileStorageOptions().RootPath;
            keysPath = Path.Combine(storageRoot, "_keys");
        }

        services.AddDataProtection()
            .SetApplicationName("Murekkep")
            .PersistKeysToFileSystem(new DirectoryInfo(Path.GetFullPath(keysPath)));
        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
    }

    /// <summary>
    /// Arka plan işleri (02-MIMARI.md §9): Hangfire, MSSQL depolama (şema <c>HangFire</c>, ilk çalışmada kurulur).
    /// Testte <c>BackgroundJobs:Mode=Inline</c>.
    /// </summary>
    private static void AddBackgroundJobs(IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(BackgroundJobOptions.SectionName).Get<BackgroundJobOptions>() ?? new();
        services.Configure<BackgroundJobOptions>(configuration.GetSection(BackgroundJobOptions.SectionName));
        services.AddScoped<StatementsZipJob>();
        services.AddScoped<CleanupExpiredFilesJob>();
        services.AddScoped<SendMailJob>();

        if (string.Equals(options.Mode, BackgroundJobOptions.InlineMode, StringComparison.OrdinalIgnoreCase))
        {
            services.AddScoped<IBackgroundJobs, InlineBackgroundJobs>();
            return;
        }

        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default tanımlı değil.");
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(connectionString, new SqlServerStorageOptions
            {
                SchemaName = "HangFire",
                PrepareSchemaIfNecessary = true,
                QueuePollInterval = TimeSpan.FromSeconds(2),
            }));
        services.AddHangfireServer(o => o.WorkerCount = Math.Clamp(Environment.ProcessorCount, 2, 4));
        services.AddScoped<IBackgroundJobs, HangfireBackgroundJobs>();
    }

    /// <summary>Zamanlanmış işleri kaydeder (uygulama açılışında). Inline modda bir şey yapmaz.</summary>
    public static WebApplication UseBackgroundJobSchedules(this WebApplication app)
    {
        var options = app.Configuration.GetSection(BackgroundJobOptions.SectionName).Get<BackgroundJobOptions>() ?? new();
        if (string.Equals(options.Mode, BackgroundJobOptions.InlineMode, StringComparison.OrdinalIgnoreCase)) return app;

        app.Services.GetRequiredService<IRecurringJobManager>().AddOrUpdate<CleanupExpiredFilesJob>(
            CleanupExpiredFilesJob.RecurringId,
            j => j.RunAsync(CancellationToken.None),
            options.CleanupCron,
            new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul") });
        return app;
    }
}
