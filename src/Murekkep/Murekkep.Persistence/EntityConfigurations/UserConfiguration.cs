using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Murekkep.Domain.Entities;

namespace Murekkep.Persistence.EntityConfigurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.FullName).HasMaxLength(150).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.Property(u => u.NormalizedEmail).HasMaxLength(256).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(256).IsRequired();
        builder.Property(u => u.SecurityStamp).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(20).IsUnicode(false);

        builder.HasIndex(u => u.NormalizedEmail).IsUnique();
        builder.HasOne(u => u.Company)
            .WithMany(c => c.Users)
            .HasForeignKey(u => u.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        // SystemAdmin şirketsiz, şirket kullanıcısı şirketli olmalı.
        builder.ToTable(t => t.HasCheckConstraint("CK_Users_Role_Company",
            "([Role] = 'SystemAdmin' AND [CompanyId] IS NULL) OR ([Role] = 'CompanyUser' AND [CompanyId] IS NOT NULL)"));
    }
}
