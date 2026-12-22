using System.Text.Json.Serialization;
using Asp.Versioning;
using Core.CrossCuttingConcerns.Exceptions;
using Core.CrossCuttingConcerns.Logging;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application;
using Murekkep.Infrastructure;
using Murekkep.Persistence;
using Murekkep.Persistence.Contexts;
using Murekkep.WebAPI.Infrastructure;
using Murekkep.WebAPI.Middleware;
using Murekkep.WebAPI.Security;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Sunucu yazılımı yanıtta duyurulmaz.
builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);

builder.Services.AddDefaultSerilog(builder.Configuration, "Murekkep.WebAPI");

builder.Services
    .AddApplicationServices(builder.Configuration)
    .AddPersistenceServices(builder.Configuration)
    .AddInfrastructureServices(builder.Configuration);

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = InvalidModelStateResponse.Create);

builder.Services
    .AddApiVersioning(o =>
    {
        o.DefaultApiVersion = new ApiVersion(1, 0);
        o.AssumeDefaultVersionWhenUnspecified = false;
        o.ReportApiVersions = true;
        o.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddMvc()
    .AddApiExplorer(o =>
    {
        o.GroupNameFormat = "'v'V";
        o.SubstituteApiVersionInUrl = true;
    })
    .AddOpenApi();

builder.Services
    .AddJwtAuthentication(builder.Configuration)
    .AddAppAuthorization()
    .AddAuthRateLimiting(builder.Configuration);

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(CorsPolicies.Web, policy => policy
    .WithOrigins(allowedOrigins)
    .WithHeaders("Authorization", "Content-Type", "X-Client-Type", "X-Requested-With")
    .WithMethods("GET", "POST", "PUT", "DELETE")
    .AllowCredentials()
    .WithExposedHeaders("Content-Disposition", "api-supported-versions")));

builder.Services.AddHsts(o => o.MaxAge = TimeSpan.FromDays(365));

var app = builder.Build();

app.UseMiddleware<SecurityHeadersMiddleware>();
// HSTS sadece HTTPS yanıtlarında gönderilir; geliştirmede kapalı.
if (!app.Environment.IsDevelopment()) app.UseHsts();

// İstek logu dışta: hata middleware'inin ürettiği son durum kodunu (ör. 409) görür.
app.UseSerilogRequestLogging();
app.UseExceptionMiddleware();

if (app.Environment.IsDevelopment())
{
    // Frontend tipleri buradan üretilir: npm run api:types
    // Her API sürümü için ayrı doküman: /openapi/v1.json
    app.MapOpenApi().WithDocumentPerVersion().AllowAnonymous();
}

app.UseCors(CorsPolicies.Web);
app.UseAuthRateLimiting();

app.UseAuthentication();
app.UseMiddleware<SessionValidationMiddleware>();
app.UseAuthorization();

app.MapHealthChecks("/health", new HealthCheckOptions { AllowCachingResponses = false }).AllowAnonymous();
app.MapControllers();

app.UseBackgroundJobSchedules();
await app.SeedSystemAdminAsync();

await app.RunAsync();

/// <summary>Entegrasyon testleri (WebApplicationFactory) için.</summary>
public partial class Program;
