using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Domain.UnitTests;

public sealed class UserTests
{
    private static User NewUser() => User.CreateCompanyUser(Guid.NewGuid(), " Ayşe Yılmaz ", " Ayse@Firma.COM ", "hash");

    [Fact]
    public void Sirket_kullanicisi_gecici_sifreyle_olusur_ve_eposta_normalize_edilir()
    {
        var user = NewUser();

        user.Role.Should().Be(Role.CompanyUser);
        user.MustChangePassword.Should().BeTrue();
        user.IsActive.Should().BeTrue();
        user.FullName.Should().Be("Ayşe Yılmaz");
        user.Email.Should().Be("Ayse@Firma.COM");
        user.NormalizedEmail.Should().Be("ayse@firma.com");
        user.SecurityStamp.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void SystemAdmin_sirketsizdir_ve_sifre_degistirme_zorunlulugu_yoktur()
    {
        var admin = User.CreateSystemAdmin("Admin", "admin@test", "hash");
        admin.CompanyId.Should().BeNull();
        admin.MustChangePassword.Should().BeFalse();
    }

    [Fact]
    public void Kullanici_sifresini_degistirince_damga_yenilenir_ve_zorunluluk_kalkar()
    {
        var user = NewUser();
        var stamp = user.SecurityStamp;

        user.SetPasswordByUser("yeni");

        user.PasswordHash.Should().Be("yeni");
        user.MustChangePassword.Should().BeFalse();
        user.SecurityStamp.Should().NotBe(stamp);
    }

    [Fact]
    public void Admin_sifre_sifirlayinca_zorunluluk_geri_gelir_ve_damga_yenilenir()
    {
        var user = NewUser();
        user.SetPasswordByUser("x");
        var stamp = user.SecurityStamp;

        user.SetTemporaryPasswordByAdmin("gecici");

        user.MustChangePassword.Should().BeTrue();
        user.SecurityStamp.Should().NotBe(stamp);
    }

    [Fact]
    public void Pasiflestirme_damgayi_yeniler()
    {
        var user = NewUser();
        var stamp = user.SecurityStamp;

        user.Deactivate();

        user.IsActive.Should().BeFalse();
        user.SecurityStamp.Should().NotBe(stamp);
    }
}

public sealed class TokenEntityTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Refresh_token_suresi_dolunca_veya_iptal_edilince_aktif_degildir()
    {
        var token = new RefreshToken { ExpiresAt = Now.AddDays(1) };
        token.IsActive(Now).Should().BeTrue();
        token.IsActive(Now.AddDays(2)).Should().BeFalse();

        token.Revoke(Now, RefreshTokenRevokeReasons.Logout);
        token.IsActive(Now).Should().BeFalse();
        token.RevokedReason.Should().Be(RefreshTokenRevokeReasons.Logout);

        token.Revoke(Now.AddHours(1), RefreshTokenRevokeReasons.ReuseDetected);
        token.RevokedAt.Should().Be(Now, "ilk iptal bilgisi korunur");
    }

    [Fact]
    public void Sifre_sifirlama_tokeni_tek_kullanimlik_ve_30_dakikaliktir()
    {
        var token = new PasswordResetToken { ExpiresAt = Now.Add(PasswordResetToken.Lifetime) };
        PasswordResetToken.Lifetime.Should().Be(TimeSpan.FromMinutes(30));

        token.IsUsable(Now.AddMinutes(29)).Should().BeTrue();
        token.IsUsable(Now.AddMinutes(31)).Should().BeFalse();

        token.UsedAt = Now;
        token.IsUsable(Now).Should().BeFalse();
    }
}
