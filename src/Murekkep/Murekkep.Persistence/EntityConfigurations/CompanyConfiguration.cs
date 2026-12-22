using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Murekkep.Domain.Entities;

namespace Murekkep.Persistence.EntityConfigurations;

public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Title).HasMaxLength(Company.TitleMaxLength).IsRequired();
        builder.Property(c => c.TaxNumber).HasMaxLength(11).IsUnicode(false).IsRequired();
        builder.Property(c => c.TaxOffice).HasMaxLength(100);
        builder.Property(c => c.Address).HasMaxLength(500);
        builder.Property(c => c.City).HasMaxLength(50);
        builder.Property(c => c.District).HasMaxLength(50);
        builder.Property(c => c.Phone).HasMaxLength(30);
        builder.Property(c => c.Email).HasMaxLength(256);
        builder.HasOne<StoredFile>().WithMany().HasForeignKey(c => c.LogoFileId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(c => c.Title);
        builder.HasIndex(c => c.TaxNumber);
    }
}
