using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.Persistence.Contexts;
using Respawn;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(Murekkep.WebAPI.IntegrationTests.Infrastructure.ApiFactory))]

namespace Murekkep.WebAPI.IntegrationTests.Infrastructure;

/// <summary>
/// Test çalıştırması boyunca tek bir MSSQL container'ı (Testcontainers) ve gerçek API (WebApplicationFactory).
/// Veritabanı migration'larla kurulur; testler arasında <see cref="ResetDatabaseAsync"/> ile Respawn temizler.
/// Docker açık olmalıdır.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();
    private Respawner? _respawner;

    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
        ConnectionString = new SqlConnectionStringBuilder(_database.GetConnectionString())
        {
            InitialCatalog = "Murekkep_Test",
        }.ConnectionString;

        await using var scope = Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
    }

    /// <summary>Tüm tabloları boşaltır (migration geçmişi hariç). Veri yazan testler başında çağırır.</summary>
    public async Task ResetDatabaseAsync()
    {
        await using DbConnection connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        _respawner ??= await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.SqlServer,
            TablesToIgnore = ["__EFMigrationsHistory"],
        });
        await _respawner.ResetAsync(connection);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
