using Murekkep.Application.Features.Admin.Commands.CreateCompany;

namespace Murekkep.Application.UnitTests.Features;

public sealed class CompanyValidationTests
{
    private readonly CreateCompanyCommandValidator _validator = new();

    private static CreateCompanyCommand Command(string title = "Örnek A.Ş.", string taxNumber = "1234567890", string? email = null) =>
        new(title, taxNumber, null, null, null, null, null, email);

    [Theory]
    [InlineData("1234567890")] // VKN
    [InlineData("10000000146")] // TCKN
    public void Gecerli_vergi_numarasi_kabul_edilir(string taxNumber)
    {
        _validator.Validate(Command(taxNumber: taxNumber)).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("1234567891")]
    [InlineData("10000000145")]
    [InlineData("")]
    public void Gecersiz_vergi_numarasi_reddedilir(string taxNumber)
    {
        var result = _validator.Validate(Command(taxNumber: taxNumber));
        result.Errors.Should().Contain(e => e.PropertyName == "TaxNumber");
    }

    [Fact]
    public void Unvan_zorunludur_eposta_bicimi_kontrol_edilir()
    {
        _validator.Validate(Command(title: " ")).Errors.Should().Contain(e => e.PropertyName == "Title");
        _validator.Validate(Command(email: "gecersiz")).Errors.Should().Contain(e => e.PropertyName == "Email");
        _validator.Validate(Command(email: "info@firma.com")).IsValid.Should().BeTrue();
    }
}
