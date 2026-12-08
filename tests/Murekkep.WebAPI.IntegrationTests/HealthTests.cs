using System.Net;
using Microsoft.Data.SqlClient;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

public sealed class HealthTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Health_veritabani_erisilebilirken_200_Healthy_doner()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/health", UriKind.Relative), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).Should().Be("Healthy");
    }

    [Fact]
    public async Task Migrationlar_test_veritabanina_uygulanmistir()
    {
        await using var connection = new SqlConnection(factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new SqlCommand("SELECT COUNT(*) FROM __EFMigrationsHistory WHERE MigrationId LIKE '%_Initial'", connection);

        var count = (int)(await command.ExecuteScalarAsync(Ct))!;

        count.Should().Be(1);
    }
}
