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
using Serilog;

var builder = WebApplication.CreateBuilder(args);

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

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(CorsPolicies.Web, policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()
    .WithExposedHeaders("Content-Disposition", "api-supported-versions")));

var app = builder.Build();

// İstek logu dışta: hata middleware'inin ürettiği son durum kodunu (ör. 409) görür.
app.UseSerilogRequestLogging();
app.UseExceptionMiddleware();

if (app.Environment.IsDevelopment())
{
    // Frontend tipleri buradan üretilir: npm run api:types
    // Her API sürümü için ayrı doküman: /openapi/v1.json
    app.MapOpenApi().WithDocumentPerVersion();
}

app.UseCors(CorsPolicies.Web);

app.MapHealthChecks("/health", new HealthCheckOptions { AllowCachingResponses = false });
app.MapControllers();

await app.RunAsync();

/// <summary>Entegrasyon testleri (WebApplicationFactory) için.</summary>
public partial class Program;
