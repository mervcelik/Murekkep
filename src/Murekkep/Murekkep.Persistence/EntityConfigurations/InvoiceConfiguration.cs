using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Invoices;

namespace Murekkep.Persistence.EntityConfigurations;

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Direction).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.Source).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.InvoiceNo).HasMaxLength(Invoice.InvoiceNoMaxLength).IsRequired();
        builder.Property(i => i.Currency).HasMaxLength(3).IsUnicode(false).IsRequired();
        builder.Property(i => i.ExchangeRate).HasPrecision(18, 6);
        builder.Ignore(i => i.DebitCredit);

        builder.HasOne(i => i.Cari).WithMany().HasForeignKey(i => i.CariId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(i => i.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.OfficialPdfFile).WithMany().HasForeignKey(i => i.OfficialPdfFileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(i => i.Lines).WithOne().HasForeignKey(l => l.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(i => i.Notes).WithOne().HasForeignKey(n => n.InvoiceId).OnDelete(DeleteBehavior.Cascade);

        // K-059: benzersizlik silinmiş faturaları saymaz.
        builder.HasIndex(i => new { i.CompanyId, i.Direction, i.InvoiceNo })
            .IsUnique()
            .HasFilter("[DeletedAt] IS NULL")
            .HasDatabaseName("UX_Invoices_CompanyId_Direction_InvoiceNo");
        builder.HasIndex(i => new { i.CompanyId, i.Ettn })
            .IsUnique()
            .HasFilter("[Ettn] IS NOT NULL AND [DeletedAt] IS NULL")
            .HasDatabaseName("UX_Invoices_CompanyId_Ettn");
        builder.HasIndex(i => new { i.CompanyId, i.InvoiceDate });
        builder.HasIndex(i => new { i.CompanyId, i.CariId });
    }
}

public sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ToTable("InvoiceLines");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Description).HasMaxLength(InvoiceLine.DescriptionMaxLength).IsRequired();
        // Metin zaten normalize yazılır (NormalizeSearchText); ikili karşılaştırma aynı sonucu çok daha az CPU ile verir.
        builder.Property(l => l.SearchText).HasMaxLength(InvoiceLine.DescriptionMaxLength).UseCollation("Latin1_General_100_BIN2").IsRequired();
        builder.Property(l => l.UnitCode).HasMaxLength(10).IsUnicode(false);
        builder.Property(l => l.UnitName).HasMaxLength(UnitCodes.NameMaxLength).IsRequired();
        builder.Property(l => l.Quantity).HasPrecision(18, 4);
        builder.Property(l => l.UnitPrice).HasPrecision(18, 4);
        builder.Property(l => l.DiscountValue).HasPrecision(18, 4);
        builder.Property(l => l.DiscountType).HasConversion<string>().HasMaxLength(20);
        // Birim fiyat araması (Faz 7) için.
        builder.HasIndex(l => l.SearchText);
        builder.HasIndex(l => new { l.InvoiceId, l.LineNo });
    }
}

public sealed class InvoiceNoteConfiguration : IEntityTypeConfiguration<InvoiceNote>
{
    public void Configure(EntityTypeBuilder<InvoiceNote> builder)
    {
        builder.ToTable("InvoiceNotes");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Text).HasMaxLength(InvoiceNote.TextMaxLength).IsRequired();
        builder.Property(n => n.AuthorName).HasMaxLength(150).IsRequired();
    }
}

public sealed class CariTransactionConfiguration : IEntityTypeConfiguration<CariTransaction>
{
    public void Configure(EntityTypeBuilder<CariTransaction> builder)
    {
        builder.ToTable("CariTransactions");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Type).HasConversion<string>().HasMaxLength(40);
        builder.Property(t => t.DebitCredit).HasConversion<string>().HasMaxLength(10);
        builder.Property(t => t.SourceType).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.DocumentNo).HasMaxLength(CariTransaction.DocumentNoMaxLength);
        builder.Property(t => t.Description).HasMaxLength(CariTransaction.DescriptionMaxLength);
        builder.Property(t => t.Currency).HasMaxLength(3).IsUnicode(false).IsRequired();
        builder.Property(t => t.ExchangeRate).HasPrecision(18, 6);
        builder.Property(t => t.PaymentMethod).HasConversion<string>().HasMaxLength(20);

        builder.OwnsOne(t => t.Instrument, i =>
        {
            i.ToTable("CariTransactionInstruments");
            i.WithOwner().HasForeignKey("CariTransactionId");
            i.HasKey("CariTransactionId");
            i.Property(x => x.Number).HasMaxLength(TransactionInstrument.NumberMaxLength).IsRequired();
            i.Property(x => x.BankName).HasMaxLength(TransactionInstrument.BankMaxLength);
            i.Property(x => x.BranchName).HasMaxLength(TransactionInstrument.BranchMaxLength);
            i.Property(x => x.PartyName).HasMaxLength(TransactionInstrument.PartyMaxLength);
        });
        builder.Navigation(t => t.Instrument).AutoInclude();

        builder.HasOne<Cari>().WithMany().HasForeignKey(t => t.CariId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(t => t.CompanyId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => new { t.CompanyId, t.CariId, t.Date });
        builder.HasIndex(t => new { t.SourceType, t.SourceId });
        // Vade raporu ve ana ekranın vade listeleri.
        builder.HasIndex(t => new { t.CompanyId, t.DueDate }).HasFilter("[DueDate] IS NOT NULL AND [DeletedAt] IS NULL");
    }
}

public sealed class StoredFileConfiguration : IEntityTypeConfiguration<StoredFile>
{
    public void Configure(EntityTypeBuilder<StoredFile> builder)
    {
        builder.ToTable("StoredFiles");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(f => f.Path).HasMaxLength(400).IsUnicode(false).IsRequired();
        builder.Property(f => f.FileName).HasMaxLength(StoredFile.FileNameMaxLength).IsRequired();
        builder.Property(f => f.ContentType).HasMaxLength(100).IsUnicode(false).IsRequired();
        builder.HasOne<Company>().WithMany().HasForeignKey(f => f.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(f => f.ExpiresAt).HasFilter("[ExpiresAt] IS NOT NULL");
    }
}
