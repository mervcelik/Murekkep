using Murekkep.Application.Services.ReadServices;
using Murekkep.Persistence.ReadServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Persistence.Contexts;
using Murekkep.Persistence.Interceptors;
using Murekkep.Persistence.Repositories;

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
        services.AddScoped<TenantInterceptor>();
        services.AddScoped<CarryOverStaleInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            // Not: EnableRetryOnFailure kullanılmaz — yeniden deneme stratejisi TransactionScope
            // (ITransactionalRequest) ile birlikte çalışmaz ve hata fırlatır.
            // Birden fazla koleksiyon Include'u (fatura: kalemler + notlar) kartezyen patlamasın diye ayrı sorgular.
            options.UseSqlServer(connectionString, sql => sql
                .MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)
                .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));
            // Sıra önemli: önce kiracı ataması, sonra devir "güncel değil" işareti, en son denetim alanları.
            options.AddInterceptors(
                sp.GetRequiredService<TenantInterceptor>(),
                sp.GetRequiredService<CarryOverStaleInterceptor>(),
                sp.GetRequiredService<AuditInterceptor>());
        });

        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICariRepository, CariRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<ICariTransactionRepository, CariTransactionRepository>();
        services.AddScoped<IStoredFileRepository, StoredFileRepository>();
        services.AddScoped<ICarryOverRepository, CarryOverRepository>();
        services.AddScoped<ICarryOverRunRepository, CarryOverRunRepository>();
        services.AddScoped<ICarryOverLock, CarryOverLock>();
        services.AddScoped<IExportJobRepository, ExportJobRepository>();
        services.AddScoped<IMailSettingsRepository, MailSettingsRepository>();
        services.AddScoped<IMailTemplateRepository, MailTemplateRepository>();
        services.AddScoped<IMailLogRepository, MailLogRepository>();
        services.AddScoped<IStatementReadService, StatementReadService>();
        services.AddScoped<IReportReadService, ReportReadService>();
        services.AddScoped<IDashboardReadService, DashboardReadService>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();

        return services;
    }
}
