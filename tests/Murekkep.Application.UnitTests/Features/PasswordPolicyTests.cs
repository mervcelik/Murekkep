using Murekkep.Application.Features.Admin.Commands.CreateCompanyUser;
using Murekkep.Application.Features.Auth.Commands.ChangePassword;

namespace Murekkep.Application.UnitTests.Features;

public sealed class PasswordPolicyTests
{
    private readonly ChangePasswordCommandValidator _validator = new();

    [Theory]
    [InlineData("Sifre123")]
    [InlineData("abcdefg1")]
    [InlineData("ÇokGüçlü1")]
    [InlineData("12345678a")]
    public void Politikaya_uyan_sifre_gecerlidir(string password)
    {
        _validator.Validate(new ChangePasswordCommand("eski", password)).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "boş")]
    [InlineData("Abc123", "8 karakterden kısa")]
    [InlineData("abcdefgh", "rakam yok")]
    [InlineData("12345678", "harf yok")]
    public void Politikaya_uymayan_sifre_reddedilir(string password, string reason)
    {
        var result = _validator.Validate(new ChangePasswordCommand("eski", password));

        result.IsValid.Should().BeFalse(reason);
        result.Errors.Should().Contain(e => e.PropertyName == "NewPassword");
    }

    [Fact]
    public void Cok_uzun_sifre_reddedilir()
    {
        _validator.Validate(new ChangePasswordCommand("eski", new string('a', 128) + "1")).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Admin_gecici_sifresi_de_ayni_politikaya_tabidir()
    {
        var validator = new CreateCompanyUserCommandValidator();

        validator.Validate(new CreateCompanyUserCommand(Guid.NewGuid(), "Ayşe", "ayse@test.com", "kisa")).IsValid.Should().BeFalse();
        validator.Validate(new CreateCompanyUserCommand(Guid.NewGuid(), "Ayşe", "ayse@test.com", "Gecici123")).IsValid.Should().BeTrue();
    }
}
