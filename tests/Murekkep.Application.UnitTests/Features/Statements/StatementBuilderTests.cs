using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.ReadServices;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.UnitTests.Features.Statements;

/// <summary>Ekstre veri modeli (Faz 6): devir satırı, yürüyen bakiye, toplamlar — PDF'ten bağımsız.</summary>
public sealed class StatementBuilderTests
{
    private static readonly StatementCompanyDto Company = new("Örnek A.Ş.", "1234567890", null, null, null, null, null, null);
    private static readonly StatementCariDto Cari = new(Guid.NewGuid(), "Deniz Gıda", "1111111114", null, null, null, null);

    private static StatementSourceRow Row(string date, TransactionType type, DebitCredit dc, decimal amount,
        TransactionSourceType source = TransactionSourceType.Manual, string? doc = null, string? instrument = null,
        string? description = null, string? due = null) =>
        new(Guid.NewGuid(), DateOnly.Parse(date), type, source, doc, instrument, description,
            due is null ? null : DateOnly.Parse(due), dc, amount);

    [Fact]
    public void Devir_hareketler_yuruyen_bakiye_ve_toplamlar()
    {
        var source = new StatementSource(1000m,
        [
            Row("2026-02-01", TransactionType.SalesInvoice, DebitCredit.Debit, 500m, TransactionSourceType.Invoice, "SAT1",
                description: "Satış faturası SAT1", due: "2026-03-01"),
            Row("2026-02-10", TransactionType.Collection, DebitCredit.Credit, 1200.50m, description: "Nakit"),
            Row("2026-03-01", TransactionType.ReceivedCheque, DebitCredit.Credit, 400m, instrument: "CK-77", due: "2026-06-01"),
        ]);

        var s = StatementBuilder.Build(Company, Cari, 2026, source);

        s.OpeningBalance.Should().Be(1000m);
        s.PeriodStart.Should().Be(new DateOnly(2026, 1, 1));
        s.PeriodEnd.Should().Be(new DateOnly(2026, 12, 31));
        s.Rows.Select(r => r.Balance).Should().Equal(1500m, 299.50m, -100.50m);
        s.Rows[0].Should().Match<StatementRowDto>(r => r.Debit == 500m && r.Credit == 0m && r.DocumentNo == "SAT1"
            && r.TypeLabel == "Satış faturası" && r.Description == null && r.DueDate == new DateOnly(2026, 3, 1));
        s.Rows[1].Description.Should().Be("Nakit");
        s.Rows[2].DocumentNo.Should().Be("CK-77", "çek/senet numarası belge no olarak gösterilir");
        s.TotalDebit.Should().Be(1500m, "devir (borç) toplamlara dahil");
        s.TotalCredit.Should().Be(1600.50m);
        s.ClosingBalance.Should().Be(-100.50m).And.Be(s.Rows[^1].Balance);
    }

    [Fact]
    public void Alacak_yonlu_devir_toplam_alacaga_girer()
    {
        var s = StatementBuilder.Build(Company, Cari, 2026,
            new StatementSource(-250m, [Row("2026-05-05", TransactionType.Payment, DebitCredit.Debit, 100m)]));

        s.TotalDebit.Should().Be(100m);
        s.TotalCredit.Should().Be(250m);
        s.ClosingBalance.Should().Be(-150m);
    }

    [Fact]
    public void Elle_devir_hareketi_devir_satirina_katilir_hareket_olarak_tekrar_gorunmez()
    {
        var source = new StatementSource(0m,
        [
            Row("2026-01-01", TransactionType.CarryOver, DebitCredit.Credit, 900m, TransactionSourceType.CarryOver),
            Row("2026-04-04", TransactionType.DebitNote, DebitCredit.Debit, 100m),
        ]);

        var s = StatementBuilder.Build(Company, Cari, 2026, source);

        s.OpeningBalance.Should().Be(-900m);
        s.Rows.Should().ContainSingle().Which.Balance.Should().Be(-800m);
        s.ClosingBalance.Should().Be(-800m);
    }

    [Fact]
    public void Hareketsiz_yil_sadece_devir_ve_kapanis()
    {
        var s = StatementBuilder.Build(Company, Cari, 2027, new StatementSource(42.10m, []));
        s.Rows.Should().BeEmpty();
        (s.TotalDebit, s.TotalCredit, s.ClosingBalance).Should().Be((42.10m, 0m, 42.10m));
    }

    [Fact]
    public void Dosya_adi_yil_ve_ASCII_unvan_icerir() =>
        StatementBuilder.FileStem("Çağ Gıda Ltd. Şti.", 2026).Should().Be("Ekstre-2026-Cag-Gida-Ltd-Sti");
}
