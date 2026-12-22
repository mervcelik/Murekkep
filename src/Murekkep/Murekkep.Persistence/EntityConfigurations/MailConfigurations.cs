using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Murekkep.Domain.Entities;

namespace Murekkep.Persistence.EntityConfigurations;

public sealed class MailSettingsConfiguration : IEntityTypeConfiguration<MailSettings>
{
    public void Configure(EntityTypeBuilder<MailSettings> builder)
    {
        builder.ToTable("MailSettings");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Host).HasMaxLength(MailSettings.HostMaxLength).IsRequired();
        builder.Property(s => s.Security).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.Username).HasMaxLength(MailSettings.UsernameMaxLength);
        // Data Protection çıktısı düz metinden uzundur.
        builder.Property(s => s.EncryptedPassword).HasMaxLength(2000);
        builder.Property(s => s.FromName).HasMaxLength(MailSettings.FromNameMaxLength).IsRequired();
        builder.Property(s => s.FromAddress).HasMaxLength(MailSettings.FromAddressMaxLength).IsRequired();
        builder.HasOne<Company>().WithMany().HasForeignKey(s => s.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(s => s.CompanyId).IsUnique();
    }
}

public sealed class MailTemplateConfiguration : IEntityTypeConfiguration<MailTemplate>
{
    public void Configure(EntityTypeBuilder<MailTemplate> builder)
    {
        builder.ToTable("MailTemplates");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Subject).HasMaxLength(MailTemplate.SubjectMaxLength);
        builder.Property(t => t.Body).IsRequired();
        builder.HasOne<Company>().WithMany().HasForeignKey(t => t.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(t => new { t.CompanyId, t.Kind }).IsUnique();
    }
}

public sealed class MailLogConfiguration : IEntityTypeConfiguration<MailLog>
{
    public void Configure(EntityTypeBuilder<MailLog> builder)
    {
        builder.ToTable("MailLogs");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Recipients).HasMaxLength(MailLog.RecipientsMaxLength).IsRequired();
        builder.Property(l => l.Subject).HasMaxLength(MailLog.SubjectMaxLength).IsRequired();
        builder.Property(l => l.Body).IsRequired();
        builder.Property(l => l.Error).HasMaxLength(MailLog.ErrorMaxLength);
        builder.HasOne<Company>().WithMany().HasForeignKey(l => l.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Invoice>().WithMany().HasForeignKey(l => l.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Cari>().WithMany().HasForeignKey(l => l.CariId).OnDelete(DeleteBehavior.Restrict);
        // Gönderim geçmişi ve günlük sınır sayımı.
        builder.HasIndex(l => new { l.CompanyId, l.CreatedAt });
        builder.HasIndex(l => new { l.CompanyId, l.InvoiceId });
        builder.HasIndex(l => new { l.CompanyId, l.CariId });
    }
}
