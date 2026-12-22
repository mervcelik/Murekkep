using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Murekkep.Domain.Entities;

namespace Murekkep.Persistence.EntityConfigurations;

public sealed class CarryOverConfiguration : IEntityTypeConfiguration<CarryOver>
{
    public void Configure(EntityTypeBuilder<CarryOver> builder)
    {
        builder.ToTable("CarryOvers");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.DebitCredit).HasConversion<string>().HasMaxLength(10);
        builder.Property(c => c.Source).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Currency).HasMaxLength(3).IsUnicode(false).IsRequired();
        builder.Property(c => c.ExchangeRate).HasPrecision(18, 6);

        builder.HasOne<Cari>().WithMany().HasForeignKey(c => c.CariId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(c => c.CompanyId).OnDelete(DeleteBehavior.Restrict);

        // İdempotent devir: bir cari için bir yılda tek devir (silinmişler hariç).
        builder.HasIndex(c => new { c.CompanyId, c.CariId, c.Year }).IsUnique().HasFilter("[DeletedAt] IS NULL");
        builder.HasIndex(c => new { c.CompanyId, c.Year });
    }
}

public sealed class CarryOverRunConfiguration : IEntityTypeConfiguration<CarryOverRun>
{
    public void Configure(EntityTypeBuilder<CarryOverRun> builder)
    {
        builder.ToTable("CarryOverRuns");
        builder.HasKey(r => r.Id);
        builder.HasOne<Company>().WithMany().HasForeignKey(r => r.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.CompanyId, r.Year }).IsUnique().HasFilter("[DeletedAt] IS NULL");
    }
}
