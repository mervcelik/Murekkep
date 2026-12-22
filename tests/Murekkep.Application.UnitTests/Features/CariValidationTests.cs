using Murekkep.Application.Features.Cariler.Commands.CreateCari;
using Murekkep.Application.Features.Cariler.Rules;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.UnitTests.Features;

public sealed class CariValidationTests
{
    private readonly CreateCariCommandValidator _validator = new();

    private static CreateCariCommand Command(string title = "Örnek Ticaret", string taxNumber = "1234567890", string? email = null) =>
        new(title, taxNumber, null, email, null, null, null, null, null, null);

    [Fact]
    public void Sadece_unvan_ve_vergi_no_zorunludur()
    {
        _validator.Validate(Command()).IsValid.Should().BeTrue();

        var empty = _validator.Validate(Command(title: " ", taxNumber: ""));
        empty.Errors.Select(e => e.PropertyName).Distinct().Should().BeEquivalentTo(["Title", "TaxNumber"]);
    }

    [Theory]
    [InlineData("1234567890")] // VKN
    [InlineData("10000000146")] // TCKN
    public void Gecerli_VKN_ve_TCKN_kabul_edilir(string taxNumber) =>
        _validator.Validate(Command(taxNumber: taxNumber)).IsValid.Should().BeTrue();

    [Theory]
    [InlineData("1234567891")] // kontrol hanesi yanlış
    [InlineData("10000000145")]
    [InlineData("01234567890")] // TCKN 0 ile başlayamaz
    [InlineData("12345")]
    [InlineData("12345abcde")]
    public void Gecersiz_VKN_ve_TCKN_reddedilir(string taxNumber) =>
        _validator.Validate(Command(taxNumber: taxNumber)).Errors.Should().Contain(e => e.PropertyName == "TaxNumber");

    [Fact]
    public void Opsiyonel_eposta_bossa_veya_gecerliyse_kabul_edilir_gecersizse_reddedilir()
    {
        _validator.Validate(Command(email: null)).IsValid.Should().BeTrue();
        _validator.Validate(Command(email: " ")).IsValid.Should().BeTrue();
        _validator.Validate(Command(email: "muhasebe@firma.com.tr")).IsValid.Should().BeTrue();
        _validator.Validate(Command(email: "muhasebe@")).Errors.Should().Contain(e => e.PropertyName == "Email");
    }

    [Fact]
    public void Uzun_alanlar_reddedilir()
    {
        var command = Command() with { Title = new string('a', Cari.TitleMaxLength + 1), Note = new string('n', Cari.NoteMaxLength + 1) };
        _validator.Validate(command).Errors.Select(e => e.PropertyName).Should().Contain(["Title", "Note"]);
    }

    [Fact]
    public void Kaydederken_bosluklar_temizlenir_bos_alanlar_null_olur()
    {
        var cari = new Cari();
        CariInfoValidator.Apply(Command(title: "  Işık Ltd.  ", taxNumber: " 1234567890 ", email: "  ") with { City = " İzmir " }, cari);

        cari.Title.Should().Be("Işık Ltd.");
        cari.TaxNumber.Should().Be("1234567890");
        cari.Email.Should().BeNull();
        cari.City.Should().Be("İzmir");
        cari.Currency.Should().Be("TRY");
    }
}
