using Murekkep.Domain.ValueObjects;

namespace Murekkep.Domain.UnitTests;

public sealed class MoneyTests
{
    [Fact]
    public void Ayni_para_biriminde_toplanir_ve_cikarilir()
    {
        (Money.TryAmount(10.25m) + Money.TryAmount(0.75m)).Should().Be(Money.TryAmount(11m));
        (Money.TryAmount(10m) - Money.TryAmount(2.5m)).Should().Be(Money.TryAmount(7.5m));
    }

    [Fact]
    public void Farkli_para_birimiyle_toplama_hata_verir()
    {
        var act = () => Money.TryAmount(10m) + new Money(5m, "USD");
        act.Should().Throw<InvalidOperationException>().WithMessage("*TRY*USD*");
    }

    [Theory]
    [InlineData(100.005, 100.01)]
    [InlineData(-100.005, -100.01)]
    [InlineData(2.344, 2.34)]
    [InlineData(0.125, 0.13)]
    public void Yarim_degerler_sifirdan_uzaga_yuvarlanir(decimal value, decimal expected) =>
        Money.TryAmount(value).Round().Amount.Should().Be(expected);
}
