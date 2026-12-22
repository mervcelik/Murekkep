using MediatR;
using Murekkep.Application.Features.Auth.Commands.SeedSystemAdmin;

namespace Murekkep.WebAPI.Infrastructure;

/// <summary>
/// Başlangıçta ilk SystemAdmin hesabını oluşturur. Bilgiler ortam değişkeninden:
/// <c>SystemAdmin__Email</c>, <c>SystemAdmin__Password</c>, (isteğe bağlı) <c>SystemAdmin__FullName</c>.
/// Tanımlı değilse hiçbir şey yapmaz. Hata uygulamayı durdurmaz, loglanır.
/// </summary>
internal static class SystemAdminSeeder
{
    public static async Task SeedSystemAdminAsync(this WebApplication app)
    {
        var section = app.Configuration.GetSection("SystemAdmin");
        var email = section["Email"];
        var password = section["Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        try
        {
            await using var scope = app.Services.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            await sender.Send(new SeedSystemAdminCommand(email, password, section["FullName"] ?? "Sistem Yöneticisi"));
        }
#pragma warning disable CA1031 // Başlangıç tohumlaması uygulamayı düşürmemeli; hata loglanır.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            app.Logger.LogError(ex, "SystemAdmin hesabı oluşturulamadı. Veritabanı güncel mi (dotnet ef database update)?");
        }
    }
}
