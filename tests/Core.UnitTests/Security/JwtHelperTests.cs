using System.Security.Claims;
using Core.Security.JWT;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Core.UnitTests.Security;

public sealed class JwtHelperTests
{
    private static readonly TokenOptions Options = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SecurityKey = new string('k', 32),
        AccessTokenExpirationMinutes = 15,
    };

    private static async Task<TokenValidationResult> ValidateAsync(string token, TimeProvider? time = null)
    {
        var parameters = JwtValidation.CreateParameters(Options, "sub", "role");
        if (time is not null)
            parameters.LifetimeValidator = (nbf, exp, _, p) =>
            {
                var now = time.GetUtcNow().UtcDateTime;
                return (nbf is null || nbf <= now + p.ClockSkew) && exp is not null && exp > now - p.ClockSkew;
            };
        return await new JsonWebTokenHandler().ValidateTokenAsync(token, parameters);
    }

    [Fact]
    public async Task Uretilen_token_dogrulanir_ve_claimleri_tasir()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var helper = new JwtHelper(Options, time);

        var token = helper.CreateToken([new Claim("sub", "u1"), new Claim("role", "CompanyUser")]);
        var result = await ValidateAsync(token.Token);

        result.IsValid.Should().BeTrue();
        result.ClaimsIdentity.FindFirst("sub")!.Value.Should().Be("u1");
        result.ClaimsIdentity.FindFirst("jti").Should().NotBeNull();
        token.ExpiresAt.Should().Be(time.GetUtcNow().UtcDateTime.AddMinutes(15));
    }

    [Fact]
    public async Task Her_tokenin_jti_degeri_farklidir()
    {
        var helper = new JwtHelper(Options, TimeProvider.System);
        var a = new JsonWebToken(helper.CreateToken([new Claim("sub", "u")]).Token);
        var b = new JsonWebToken(helper.CreateToken([new Claim("sub", "u")]).Token);
        a.Id.Should().NotBe(b.Id);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Suresi_dolmus_token_reddedilir()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var token = new JwtHelper(Options, time).CreateToken([new Claim("sub", "u")]).Token;

        time.Advance(TimeSpan.FromMinutes(16)); // 15 dk ömür + 30 sn tolerans geçti
        var result = await ValidateAsync(token, time);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Baska_anahtarla_imzalanmis_token_reddedilir()
    {
        var other = new TokenOptions { Issuer = Options.Issuer, Audience = Options.Audience, SecurityKey = new string('x', 32) };
        var token = new JwtHelper(other, TimeProvider.System).CreateToken([new Claim("sub", "u")]).Token;

        (await ValidateAsync(token)).IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Imzasiz_alg_none_token_reddedilir()
    {
        var unsigned = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Options.Issuer,
            Audience = Options.Audience,
            Subject = new ClaimsIdentity([new Claim("sub", "u"), new Claim("role", "SystemAdmin")]),
            Expires = DateTime.UtcNow.AddMinutes(5),
        });

        (await ValidateAsync(unsigned)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("", "aud", "12345678901234567890123456789012")]
    [InlineData("iss", "aud", "kisa-anahtar")]
    public void Eksik_veya_zayif_ayarla_olusturulamaz(string issuer, string audience, string key)
    {
        var act = () => new JwtHelper(new TokenOptions { Issuer = issuer, Audience = audience, SecurityKey = key }, TimeProvider.System);
        act.Should().Throw<InvalidOperationException>();
    }
}
