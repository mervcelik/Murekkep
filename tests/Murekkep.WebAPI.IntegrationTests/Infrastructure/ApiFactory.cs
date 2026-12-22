using System.Data.Common;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.Application.Features.Auth.Commands.SeedSystemAdmin;
using Murekkep.Persistence.Contexts;
using Respawn;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(Murekkep.WebAPI.IntegrationTests.Infrastructure.ApiFactory))]

// Testler tek veritabanını paylaşır ve her test başında temizler; paralel çalışamazlar.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace Murekkep.WebAPI.IntegrationTests.Infrastructure;

/// <summary>
/// Test çalıştırması boyunca tek bir MSSQL ve Mailpit container'ı (Testcontainers) ve gerçek API
/// (WebApplicationFactory). Veritabanı migration'larla kurulur; testler arasında <see cref="ResetDatabaseAsync"/>
/// ile Respawn temizler ve SystemAdmin hesabı yeniden oluşturulur. Docker açık olmalıdır.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@murekkep.test";
    public const string AdminPassword = "Admin12345";
    public const string TokenIssuer = "murekkep-api";
    public const string TokenAudience = "murekkep-clients";
    public const string TokenKey = "entegrasyon-testi-icin-gizli-anahtar-0123456789";
    private const int MailpitSmtpPort = 1025;
    private const int MailpitHttpPort = 8025;

    private readonly MsSqlContainer _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();

    private readonly IContainer _mailpit = new ContainerBuilder("axllent/mailpit:latest")
        .WithPortBinding(MailpitSmtpPort, true)
        .WithPortBinding(MailpitHttpPort, true)
        // Şirket SMTP ayarı kullanıcı adı/şifre içerir; Mailpit TLS'siz bağlantıda her kimliği kabul etsin.
        .WithEnvironment("MP_SMTP_AUTH_ACCEPT_ANY", "1")
        .WithEnvironment("MP_SMTP_AUTH_ALLOW_INSECURE", "1")
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(MailpitHttpPort).ForPath("/livez")))
        .Build();

    private Respawner? _respawner;

    public string ConnectionString { get; private set; } = string.Empty;

    public Mailpit Mailpit { get; private set; } = null!;

    /// <summary>Mailpit SMTP adresi (şirket mail ayarlarında kullanılır).</summary>
    public string MailpitHost => _mailpit.Hostname;

    public int MailpitSmtpPortMapped => _mailpit.GetMappedPublicPort(MailpitSmtpPort);

    /// <summary>Test çalıştırmasına özel dosya deposu kökü (sonunda silinir).</summary>
    public string StorageRoot { get; } = Path.Combine(Path.GetTempPath(), "murekkep-tests", Guid.NewGuid().ToString("N"));

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_database.StartAsync(), _mailpit.StartAsync());
        ConnectionString = new SqlConnectionStringBuilder(_database.GetConnectionString())
        {
            InitialCatalog = "Murekkep_Test",
        }.ConnectionString;
        Mailpit = new Mailpit(new Uri($"http://{_mailpit.Hostname}:{_mailpit.GetMappedPublicPort(MailpitHttpPort)}"));

        await using var scope = Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("TokenOptions:Issuer", TokenIssuer);
        builder.UseSetting("TokenOptions:Audience", TokenAudience);
        builder.UseSetting("TokenOptions:SecurityKey", TokenKey);
        // Testler aynı IP'den çok giriş yapar; hız sınırı ayrı testte düşük değerle denenir.
        builder.UseSetting("RateLimiting:Auth:PerIpPermitLimit", "100000");
        builder.UseSetting("RateLimiting:Auth:PerEmailPermitLimit", "100000");
        builder.UseSetting("SystemMail:Host", _mailpit.Hostname);
        builder.UseSetting("SystemMail:Port", _mailpit.State == TestcontainersStates.Running
            ? _mailpit.GetMappedPublicPort(MailpitSmtpPort).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : "1025");
        builder.UseSetting("SystemMail:Security", "None");
        builder.UseSetting("SystemMail:FromAddress", "no-reply@murekkep.test");
        builder.UseSetting("App:WebBaseUrl", "http://web.test");
        // Şirket SMTP'si testte Mailpit (localhost, 1025 dışı port); bağlantı kuralı ayrı birim testinde denenir.
        builder.UseSetting("CompanyMail:AllowAnyPort", "true");
        builder.UseSetting("CompanyMail:AllowPrivateNetwork", "true");
        builder.UseSetting("FileStorage:RootPath", StorageRoot);
        // Arka plan işleri aynı süreçte hemen çalışır; Hangfire kurulmaz (Respawn tabloları da temiz kalır).
        builder.UseSetting("BackgroundJobs:Mode", "Inline");
    }

    /// <summary>
    /// Tüm tabloları boşaltır (migration geçmişi hariç), Mailpit kutusunu temizler ve SystemAdmin'i yeniden oluşturur.
    /// Veri yazan testler başında çağırır.
    /// </summary>
    public async Task ResetDatabaseAsync()
    {
        await using (DbConnection connection = new SqlConnection(ConnectionString))
        {
            await connection.OpenAsync();
            _respawner ??= await Respawner.CreateAsync(connection, new RespawnerOptions
            {
                DbAdapter = DbAdapter.SqlServer,
                TablesToIgnore = ["__EFMigrationsHistory"],
            });
            await _respawner.ResetAsync(connection);
        }

        await Mailpit.DeleteAllAsync();

        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SeedSystemAdminCommand(AdminEmail, AdminPassword));
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
        await _mailpit.DisposeAsync();
        if (Directory.Exists(StorageRoot)) Directory.Delete(StorageRoot, recursive: true);
    }
}
