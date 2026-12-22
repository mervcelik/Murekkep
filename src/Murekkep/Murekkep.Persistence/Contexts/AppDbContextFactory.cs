using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Murekkep.Application.Services.Abstractions;

namespace Murekkep.Persistence.Contexts;

/// <summary>
/// Sadece <c>dotnet ef</c> komutları için (migration üretimi). Bağlantı cümlesi ortam değişkeninden okunur;
/// yoksa yerel geliştirme adresi kullanılır (migration üretmek için bağlantı gerekmez).
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Server=localhost,1433;Database=Murekkep;Integrated Security=false;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new AppDbContext(options, new NoUser());
    }

    private sealed class NoUser : ICurrentUser
    {
        public bool IsAuthenticated => false;
        public Guid? UserId => null;
        public Guid? CompanyId => null;
        public string? Role => null;
    }
}
