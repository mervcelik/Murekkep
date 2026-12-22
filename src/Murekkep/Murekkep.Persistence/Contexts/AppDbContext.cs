using Core.Persistence.QueryFilters;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Domain.Entities;
using Murekkep.Persistence.QueryFilters;

namespace Murekkep.Persistence.Contexts;

/// <summary>
/// Uygulamanın tek veritabanı bağlamı. Global filtreler: yumuşak silme (<see cref="QueryFilterNames.SoftDelete"/>)
/// ve kiracı (<see cref="TenantQueryFilter.Name"/>, token'daki <c>cid</c>).
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser) : DbContext(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Cari> Cariler => Set<Cari>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<InvoiceNote> InvoiceNotes => Set<InvoiceNote>();
    public DbSet<CariTransaction> CariTransactions => Set<CariTransaction>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<ExportJob> ExportJobs => Set<ExportJob>();
    public DbSet<CarryOver> CarryOvers => Set<CarryOver>();
    public DbSet<CarryOverRun> CarryOverRuns => Set<CarryOverRun>();
    public DbSet<MailSettings> MailSettings => Set<MailSettings>();
    public DbSet<MailTemplate> MailTemplates => Set<MailTemplate>();
    public DbSet<MailLog> MailLogs => Set<MailLog>();

    /// <summary>Kiracı filtresinin değeri; her sorguda güncel kullanıcıdan okunur.</summary>
    public Guid? CurrentCompanyId => currentUser.CompanyId;

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateException exception) when (UniqueViolations.TryTranslate(exception) is { } conflict)
        {
            throw conflict;
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.ApplySoftDeleteQueryFilter();
        modelBuilder.ApplyTenantQueryFilter(this);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Para alanları decimal(18,2); miktar/fiyat gibi istisnalar entity yapılandırmasında belirtilir.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<string>().HaveMaxLength(500);
    }
}
