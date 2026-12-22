using Core.Security.Hashing;
using Core.Security.Tokens;

namespace Core.UnitTests.Security;

public sealed class SecureTokenTests
{
    [Fact]
    public void Uretilen_degerler_benzersiz_ve_url_guvenlidir()
    {
        var values = Enumerable.Range(0, 100).Select(_ => SecureToken.Generate()).ToList();

        values.Should().OnlyHaveUniqueItems();
        values.Should().AllSatisfy(v =>
        {
            v.Length.Should().BeGreaterThanOrEqualTo(85); // 64 bayt base64url
            v.Should().MatchRegex("^[A-Za-z0-9_-]+$");
        });
    }

    [Fact]
    public void Ozet_deterministik_ve_64_hanedir()
    {
        var token = SecureToken.Generate();
        SecureToken.Hash(token).Should().Be(SecureToken.Hash(token)).And.HaveLength(64);
        SecureToken.Hash(token).Should().NotBe(SecureToken.Hash(token + "x"));
    }
}

public sealed class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Dogru_sifre_dogrulanir_yanlis_sifre_reddedilir()
    {
        var hash = _hasher.Hash("Sifre1234");

        hash.Should().NotContain("Sifre1234");
        _hasher.Verify(hash, "Sifre1234").Should().Be(PasswordVerification.Success);
        _hasher.Verify(hash, "sifre1234").Should().Be(PasswordVerification.Failed);
    }

    [Fact]
    public void Ayni_sifrenin_ozetleri_farklidir_tuz()
    {
        _hasher.Hash("Sifre1234").Should().NotBe(_hasher.Hash("Sifre1234"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("bozuk-ozet")]
    public void Gecersiz_ozet_hata_firlatmadan_reddedilir(string hash)
    {
        _hasher.Verify(hash, "Sifre1234").Should().Be(PasswordVerification.Failed);
    }
}
