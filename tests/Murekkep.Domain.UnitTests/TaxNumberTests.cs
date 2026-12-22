using Murekkep.Domain.ValueObjects;

namespace Murekkep.Domain.UnitTests;

public sealed class TaxNumberTests
{
    [Theory]
    [InlineData("1234567890")]
    [InlineData("1111111114")]
    [InlineData("0123456789")]
    [InlineData("4700052171")]
    [InlineData("9999999994")]
    public void Gecerli_VKN_kabul_edilir(string vkn)
    {
        TaxNumber.IsValidVkn(vkn).Should().BeTrue();
        TaxNumber.IsValid(vkn).Should().BeTrue();
    }

    [Theory]
    [InlineData("1234567891")] // kontrol hanesi yanlış
    [InlineData("1111111111")]
    [InlineData("123456789")] // 9 hane
    [InlineData("12345678901")] // 11 hane → VKN değil
    [InlineData("12345A7890")]
    [InlineData("")]
    [InlineData(null)]
    public void Gecersiz_VKN_reddedilir(string? vkn)
    {
        TaxNumber.IsValidVkn(vkn).Should().BeFalse();
    }

    [Theory]
    [InlineData("10000000146")]
    [InlineData("12345678950")]
    [InlineData("98765432150")]
    public void Gecerli_TCKN_kabul_edilir(string tckn)
    {
        TaxNumber.IsValidTckn(tckn).Should().BeTrue();
        TaxNumber.IsValid(tckn).Should().BeTrue();
    }

    [Theory]
    [InlineData("10000000145")] // 11. hane yanlış
    [InlineData("10000000156")] // 10. hane yanlış
    [InlineData("01234567890")] // 0 ile başlayamaz
    [InlineData("11111111111")]
    [InlineData("1000000014")]
    [InlineData("1000000014a")]
    [InlineData(" 10000000146")]
    [InlineData(null)]
    public void Gecersiz_TCKN_reddedilir(string? tckn)
    {
        TaxNumber.IsValidTckn(tckn).Should().BeFalse();
    }
}
