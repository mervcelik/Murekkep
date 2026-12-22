using System.Reflection;
using Core.Application.Pipelines;
using Core.Security.Hashing;
using Core.Security.JWT;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.Application.Features.Admin.Rules;
using Murekkep.Application.Features.Cariler.Rules;
using Murekkep.Application.Features.CarryOvers.Rules;
using Murekkep.Application.Features.Statements.Services;
using Murekkep.Application.Features.CariTransactions.Rules;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Features.Auth.Rules;
using Murekkep.Application.Features.Auth.Services;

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

        services.AddOptions<TokenOptions>().Bind(configuration.GetSection(TokenOptions.SectionName));
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<AuthSessionIssuer>();
        services.AddScoped<AuthBusinessRules>();
        services.AddScoped<AdminBusinessRules>();
        services.AddScoped<CariBusinessRules>();
        services.AddScoped<InvoiceBusinessRules>();
        services.AddScoped<CariTransactionBusinessRules>();
        services.AddScoped<CarryOverBusinessRules>();
        services.AddScoped<StatementService>();
        services.AddScoped<Features.Mail.Rules.MailBusinessRules>();
        services.AddScoped<Features.Mail.Rules.MailSources>();
        services.AddScoped<Features.Mail.Commands.SendInvoiceMail.MailQueue>();
        services.AddScoped<Features.Reports.Services.ReportService>();
        services.AddScoped<Features.Imports.CariExcel.CariImportValidator>();

        return services;
    }
}
