using Murekkep.Domain.CarryOvers;
using Murekkep.Domain.Enums;

namespace Murekkep.Domain.UnitTests.CarryOvers;

public sealed class CarryOverRulesTests
{
    [Theory]
    [InlineData(300.5, DebitCredit.Debit)]
    [InlineData(0.01, DebitCredit.Debit)]
    [InlineData(-0.01, DebitCredit.Credit)]
    [InlineData(-1250, DebitCredit.Credit)]
    public void Pozitif_bakiye_borc_negatif_bakiye_alacak_devreder(decimal balance, DebitCredit expected) =>
        CarryOverRules.DebitCreditOf(balance).Should().Be(expected);

    [Fact]
    public void Sifir_bakiye_devredilmez() => CarryOverRules.DebitCreditOf(0m).Should().BeNull();

    [Theory]
    [InlineData(2027, "2026-12-31", true)]
    [InlineData(2027, "2025-03-01", true)]
    [InlineData(2027, "2027-01-01", false)]
    [InlineData(2027, "2027-06-30", false)]
    public void Devir_yilindan_onceki_hareket_devri_etkiler(int year, string date, bool expected) =>
        CarryOverRules.IsAffectedBy(year, DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture)).Should().Be(expected);

    [Fact]
    public void Devir_tarihi_acilis_yilinin_ilk_gunu() =>
        CarryOverRules.OpeningDate(2027).Should().Be(new DateOnly(2027, 1, 1));
}
