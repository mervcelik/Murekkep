using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Murekkep.Domain.Entities;

namespace Murekkep.Persistence.EntityConfigurations;

public sealed class CariConfiguration : IEntityTypeConfiguration<Cari>
{
    /// <summary>Türkçe kurallarla büyük/küçük harf ve aksan duyarsız arama ("ışık" = "IŞIK", "i" = "İ").</summary>
    public const string TurkishSearchCollation = "Turkish_100_CI_AI";

    public void Configure(EntityTypeBuilder<Cari> builder)
    {
        builder.ToTable("Cariler");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Title).HasMaxLength(Cari.TitleMaxLength).UseCollation(TurkishSearchCollation).IsRequired();
        builder.Property(c => c.TaxNumber).HasMaxLength(11).IsUnicode(false).IsRequired();
        builder.Property(c => c.TaxOffice).HasMaxLength(Cari.TaxOfficeMaxLength);
        builder.Property(c => c.Email).HasMaxLength(Cari.EmailMaxLength);
        builder.Property(c => c.Phone).HasMaxLength(Cari.PhoneMaxLength);
        builder.Property(c => c.Address).HasMaxLength(Cari.AddressMaxLength);
        builder.Property(c => c.City).HasMaxLength(Cari.CityMaxLength);
        builder.Property(c => c.District).HasMaxLength(Cari.DistrictMaxLength);
        builder.Property(c => c.ContactPerson).HasMaxLength(Cari.ContactPersonMaxLength);
        builder.Property(c => c.Note).HasMaxLength(Cari.NoteMaxLength);
        builder.Property(c => c.Currency).HasMaxLength(3).IsUnicode(false).IsRequired().HasDefaultValue(Cari.DefaultCurrency);

        builder.HasOne<Company>().WithMany().HasForeignKey(c => c.CompanyId).OnDelete(DeleteBehavior.Restrict);

        // K-055: şirket içinde vergi no benzersiz (pasif cariler dahil, silinmişler hariç).
        builder.HasIndex(c => new { c.CompanyId, c.TaxNumber })
            .IsUnique()
            .HasFilter("[DeletedAt] IS NULL")
            .HasDatabaseName("UX_Cariler_CompanyId_TaxNumber");
        builder.HasIndex(c => new { c.CompanyId, c.Title });
    }
}
