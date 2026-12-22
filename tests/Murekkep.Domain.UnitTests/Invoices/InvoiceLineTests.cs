using Murekkep.Domain.Entities;

namespace Murekkep.Domain.UnitTests.Invoices;

public sealed class InvoiceLineTests
{
    [Theory]
    [InlineData("  IŞIK  Kablo ", "ışık kablo")]
    [InlineData("İNCE Kalem", "ince kalem")]
    [InlineData("Çay\tŞeker  Ğ", "çay şeker ğ")]
    [InlineData("ABC-123", "abc-123")]
    public void Arama_metni_Turkce_kucuk_harf_ve_tek_bosluk(string description, string expected) =>
        InvoiceLine.NormalizeSearchText(description).Should().Be(expected);
}
