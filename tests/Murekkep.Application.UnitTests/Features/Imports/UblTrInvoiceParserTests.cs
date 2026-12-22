using Core.CrossCuttingConcerns.Exceptions;
using Murekkep.Application.Features.Imports;
using Murekkep.Application.Features.Imports.InvoiceXml;

namespace Murekkep.Application.UnitTests.Features.Imports;

/// <summary>UBL-TR okuyucu; örnekler tests/shared/einvoice altında (kişisel bilgiler temizlenmiş).</summary>
public sealed class UblTrInvoiceParserTests
{
    private static ParsedInvoice Parse(string file)
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "TestData", "einvoice", file));
        return UblTrInvoiceParser.Parse(stream);
    }

    private static BusinessException Fails(string file) =>
        Assert.Throws<BusinessException>(() => Parse(file));

    [Fact]
    public void Gercek_earsiv_ornegi_tum_alanlariyla_okunur()
    {
        var invoice = Parse("earsiv-satis-gercek.xml");

        invoice.ProfileId.Should().Be("EARSIVFATURA");
        invoice.TypeCode.Should().Be("SATIS");
        invoice.InvoiceNo.Should().Be("GIB2026000000001");
        invoice.Ettn.Should().Be(Guid.Parse("0f3b6a52-8d1e-4c7a-9b2e-5a4c3d2e1f00"));
        invoice.IssueDate.Should().Be(new DateOnly(2026, 12, 18));
        invoice.Currency.Should().Be("TRY");

        // Şahıs satıcı: ünvan yok, ad soyad kullanılır.
        invoice.Supplier.TaxNumber.Should().Be("10000000146");
        invoice.Supplier.Title.Should().Be("AYŞE YILMAZ");
        invoice.Supplier.Email.Should().Be("satici@example.com");
        invoice.Supplier.City.Should().Be("Ankara");
        invoice.Supplier.District.Should().Be("MERKEZ");
        invoice.Supplier.Address.Should().Be("ÖRNEK MAH. ÖRNEK SOKAK No:1 D:1");
        invoice.Supplier.TaxOffice.Should().Be("ÖRNEK VERGİ DAİRESİ");

        invoice.Customer.TaxNumber.Should().Be("9876543217");
        invoice.Customer.Title.Should().Be("ÖRNEK PLASTİK AMBALAJ SANAYİ VE TİCARET LİMİTED ŞİRKETİ");
        invoice.Customer.City.Should().BeNull("boş/boşluklu alanlar null olur");

        invoice.Lines.Select(l => l.Description).Should().Equal(
            "Burç Yapımı", "Döner Kafa Tamiratı", "Fan Motoru Tamiratı", "Kauçuk Merdane Taşlama", "Kemik Tornası");
        invoice.Lines.Should().AllSatisfy(l =>
        {
            l.UnitCode.Should().Be("C62");
            l.Quantity.Should().Be(1);
            l.VatPercent.Should().Be(20);
            l.DiscountAmount.Should().Be(0);
        });
        invoice.Lines.Sum(l => l.UnitPrice).Should().Be(28400);
        invoice.Totals.Should().Be(new ParsedTotals(28400, 28400, 34080, 5680, 0, 34080));
        invoice.Notes.Should().Contain("Ödeme Koşulu Vade 30 Gün").And.NotContain(string.Empty);
        invoice.WithholdingPercent.Should().BeNull();
    }

    [Fact]
    public void Coklu_kalem_birden_fazla_KDV_orani_ve_iskontolar()
    {
        var invoice = Parse("efatura-alis-coklu-kdv-iskonto.xml");

        invoice.ProfileId.Should().Be("TICARIFATURA");
        invoice.Customer.TaxNumber.Should().Be("1111111114");
        invoice.DueDate.Should().Be(new DateOnly(2027, 1, 9));
        invoice.Lines.Should().HaveCount(3);
        invoice.Lines.Select(l => l.VatPercent).Should().Equal(20m, 1m, 10m);

        var rated = invoice.Lines[0];
        rated.UnitCode.Should().Be("KGM");
        rated.DiscountAmount.Should().Be(100);
        rated.DiscountRate.Should().Be(10, "MultiplierFactorNumeric 0.1 → %10");

        invoice.Lines[1].UnitPrice.Should().Be(12.5m);
        invoice.Lines[2].DiscountAmount.Should().Be(50);
        invoice.Lines[2].DiscountRate.Should().BeNull();
        invoice.Lines[2].UnitCode.Should().Be("NIU");
        invoice.Totals.Vat.Should().Be(225.38m);
        invoice.Totals.Payable.Should().Be(1612.88m);
    }

    [Fact]
    public void Tevkifatli_fatura_yuzde_ve_tutar()
    {
        var invoice = Parse("earsiv-satis-tevkifat.xml");

        invoice.TypeCode.Should().Be("TEVKIFAT");
        invoice.WithholdingPercent.Should().Be(50);
        invoice.Totals.Withholding.Should().Be(1000);
        invoice.Totals.Vat.Should().Be(2000, "tevkifat KDV toplamına karışmaz");
        invoice.Totals.Payable.Should().Be(11000);
    }

    [Fact]
    public void Sahis_tarafinda_TCKN_ve_ad_soyad()
    {
        var invoice = Parse("earsiv-iade-sahis.xml");

        invoice.TypeCode.Should().Be("IADE");
        invoice.Supplier.TaxNumber.Should().Be("10000000146");
        invoice.Supplier.Title.Should().Be("Ali Veli");
        invoice.Supplier.City.Should().Be("Ankara");
    }

    [Fact]
    public void Dovizli_fatura_para_birimiyle_okunur()
    {
        // Reddetme kararı önizleme komutunda (K-033); okuyucu para birimini doğru verir.
        Parse("efatura-dovizli-usd.xml").Currency.Should().Be("USD");
    }

    [Fact]
    public void Bozuk_XML_anlamli_hata_verir()
    {
        var ex = Fails("bozuk.xml");
        ex.ErrorCode.Should().Be(ImportErrors.XmlInvalid);
        ex.Message.Should().Contain("XML okunamadı");
    }

    [Fact]
    public void DTD_ve_dis_varlik_iceren_XML_reddedilir()
    {
        var ex = Fails("xxe-dtd.xml");
        ex.ErrorCode.Should().Be(ImportErrors.XmlUnsafe);
    }

    [Theory]
    [InlineData("<root/>", "UBL-TR")]
    [InlineData("<Invoice xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Invoice-2\"/>", "kalem")]
    [InlineData("", "XML okunamadı")]
    public void Fatura_olmayan_veya_eksik_XML_reddedilir(string xml, string expected)
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(xml));
        var ex = Assert.Throws<BusinessException>(() => UblTrInvoiceParser.Parse(stream));
        ex.ErrorCode.Should().Be(ImportErrors.XmlInvalid);
        ex.Message.Should().Contain(expected);
    }
}
