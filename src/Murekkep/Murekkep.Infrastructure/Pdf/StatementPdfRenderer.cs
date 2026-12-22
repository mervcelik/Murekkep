using System.Globalization;
using Microsoft.Extensions.Logging;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.Abstractions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Murekkep.Infrastructure.Pdf;

/// <summary>
/// Cari ekstre PDF'i (QuestPDF, A4 dikey). Font paketle gelen Lato'dur (Türkçe karakterleri içerir); sistem fontu
/// kullanılmaz, böylece her sunucuda aynı çıktı oluşur. Tutarlar "1.234,56" biçiminde, para birimi TL.
/// </summary>
public sealed class StatementPdfRenderer(ILogger<StatementPdfRenderer> logger) : IStatementPdfRenderer
{
    private static readonly NumberFormatInfo Numbers = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        NumberDecimalDigits = 2,
    };

    /// <summary>QuestPDF paketinde gömülü gelen font.</summary>
    private const string FontFamily = "Lato";

    private const string Navy = "#0B1F4B";
    private const string Muted = "#5B6475";
    private const string Line = "#D5DAE3";
    private const string Shade = "#F2F4F8";

    static StatementPdfRenderer()
    {
        // Yıllık geliri 1 milyon USD altı: Community lisansı (CLAUDE.md, lisans notları).
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = false;
        // Fontta olmayan karakter (emoji, bozuk kodlama) ekstreyi engellemesin; yerine boş işaret basılır.
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
    }

    public byte[] Render(StatementDto statement, byte[]? logo, DateTime generatedAt)
    {
        try
        {
            return Build(statement, logo, generatedAt).GeneratePdf();
        }
        catch (Exception exception) when (logo is not null)
        {
            // Bozuk logo ekstreyi engellemesin: logosuz yeniden üret.
            logger.LogWarning(exception, "Ekstre logo ile üretilemedi; logosuz üretiliyor.");
            return Build(statement, null, generatedAt).GeneratePdf();
        }
    }

    public static string Money(decimal value) => value.ToString("N2", Numbers);

    /// <summary>Bakiye: "1.234,56 (B)" borç, "(A)" alacak, sıfırda "0,00".</summary>
    public static string Balance(decimal value) => value switch
    {
        > 0 => $"{Money(value)} (B)",
        < 0 => $"{Money(-value)} (A)",
        _ => Money(0),
    };

    private static string Date(DateOnly? date) => date?.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) ?? "";

    private static Document Build(StatementDto s, byte[]? logo, DateTime generatedAt) => Document.Create(document =>
    {
        document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(32);
            page.DefaultTextStyle(t => t.FontFamily(FontFamily).FontSize(8.5f).FontColor(Colors.Black));

            page.Header().Element(c => Header(c, s, logo, generatedAt));
            page.Content().PaddingTop(10).Element(c => Content(c, s));
            page.Footer().AlignCenter().Text(t =>
            {
                t.DefaultTextStyle(x => x.FontSize(7.5f).FontColor(Muted));
                t.Span($"{s.Company.Title} · {s.Cari.Title} · {s.Year} ekstresi · Sayfa ");
                t.CurrentPageNumber();
                t.Span(" / ");
                t.TotalPages();
            });
        });
    }).WithMetadata(new DocumentMetadata
    {
        Title = $"{s.Cari.Title} – {s.Year} Cari Hesap Ekstresi",
        Author = s.Company.Title,
        Creator = "Mürekkep",
    });

    private static void Header(IContainer container, StatementDto s, byte[]? logo, DateTime generatedAt)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                if (logo is not null)
                    row.ConstantItem(110).Height(48).AlignMiddle().AlignLeft().Image(logo).FitArea();
                row.RelativeItem().PaddingLeft(logo is null ? 0 : 10).Column(company =>
                {
                    company.Item().Text(s.Company.Title).Bold().FontSize(11).FontColor(Navy);
                    var tax = string.IsNullOrWhiteSpace(s.Company.TaxOffice)
                        ? $"VKN/TCKN: {s.Company.TaxNumber}"
                        : $"{s.Company.TaxOffice} V.D. · VKN/TCKN: {s.Company.TaxNumber}";
                    company.Item().Text(tax).FontColor(Muted);
                    var address = Join(s.Company.Address, Join(s.Company.District, s.Company.City, " / "), " ");
                    if (address.Length > 0) company.Item().Text(address).FontColor(Muted);
                    var contact = Join(s.Company.Phone, s.Company.Email, " · ");
                    if (contact.Length > 0) company.Item().Text(contact).FontColor(Muted);
                });
                row.ConstantItem(170).AlignRight().Column(title =>
                {
                    title.Item().AlignRight().Text("CARİ HESAP EKSTRESİ").Bold().FontSize(12).FontColor(Navy);
                    title.Item().AlignRight().Text($"Dönem: {Date(s.PeriodStart)} – {Date(s.PeriodEnd)}");
                    title.Item().AlignRight().Text($"Düzenleme: {generatedAt.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)}")
                        .FontColor(Muted);
                });
            });

            column.Item().PaddingTop(10).Border(0.75f).BorderColor(Line).Background(Shade).Padding(8).Row(row =>
            {
                row.RelativeItem().Column(cari =>
                {
                    cari.Item().Text("Cari").FontSize(7.5f).FontColor(Muted);
                    cari.Item().Text(s.Cari.Title).Bold().FontSize(10);
                    var address = Join(s.Cari.Address, Join(s.Cari.District, s.Cari.City, " / "), " ");
                    if (address.Length > 0) cari.Item().Text(address);
                });
                row.ConstantItem(180).Column(tax =>
                {
                    tax.Item().Text("Vergi bilgileri").FontSize(7.5f).FontColor(Muted);
                    tax.Item().Text($"VKN/TCKN: {s.Cari.TaxNumber}");
                    if (!string.IsNullOrWhiteSpace(s.Cari.TaxOffice)) tax.Item().Text($"Vergi dairesi: {s.Cari.TaxOffice}");
                });
            });
        });
    }

    private static void Content(IContainer container, StatementDto s)
    {
        container.Column(column =>
        {
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(50);   // Tarih
                    c.ConstantColumn(62);   // Belge no
                    c.ConstantColumn(70);   // Tür
                    c.RelativeColumn();     // Açıklama
                    c.ConstantColumn(50);   // Vade
                    c.ConstantColumn(62);   // Borç
                    c.ConstantColumn(62);   // Alacak
                    c.ConstantColumn(72);   // Bakiye
                });

                table.Header(h =>
                {
                    foreach (var (text, right) in new[]
                             {
                                 ("Tarih", false), ("Belge no", false), ("Tür", false), ("Açıklama", false), ("Vade", false),
                                 ("Borç (TL)", true), ("Alacak (TL)", true), ("Bakiye (TL)", true),
                             })
                    {
                        var cell = h.Cell().Background(Navy).PaddingVertical(4).PaddingHorizontal(3);
                        (right ? cell.AlignRight() : cell).Text(text).Bold().FontColor(Colors.White);
                    }
                });

                var index = 0;
                void Cells(string date, string? doc, string type, string? description, string due, decimal debit, decimal credit,
                    decimal balance, bool emphasize = false)
                {
                    var background = emphasize ? Shade : index++ % 2 == 1 ? "#FAFBFC" : Colors.White;
                    IContainer Cell() => table.Cell().Background(background).BorderBottom(0.5f).BorderColor(Line)
                        .PaddingVertical(3).PaddingHorizontal(3);
                    Cell().Text(date);
                    Cell().Text(doc ?? "");
                    Cell().Text(type);
                    Cell().Text(description ?? "");
                    Cell().Text(due);
                    Cell().AlignRight().Text(debit == 0 ? "" : Money(debit));
                    Cell().AlignRight().Text(credit == 0 ? "" : Money(credit));
                    var text = Cell().AlignRight().Text(Balance(balance));
                    if (emphasize) text.Bold();
                }

                Cells(Date(s.PeriodStart), null, "Devir", $"{s.Year - 1} yılından devreden bakiye", "",
                    Math.Max(s.OpeningBalance, 0m), Math.Max(-s.OpeningBalance, 0m), s.OpeningBalance, emphasize: true);
                foreach (var r in s.Rows)
                    Cells(Date(r.Date), r.DocumentNo, r.TypeLabel, r.Description, Date(r.DueDate), r.Debit, r.Credit, r.Balance);

                table.Cell().ColumnSpan(5).Background(Shade).PaddingVertical(4).PaddingHorizontal(3).AlignRight().Text("Toplam").Bold();
                table.Cell().Background(Shade).PaddingVertical(4).PaddingHorizontal(3).AlignRight().Text(Money(s.TotalDebit)).Bold();
                table.Cell().Background(Shade).PaddingVertical(4).PaddingHorizontal(3).AlignRight().Text(Money(s.TotalCredit)).Bold();
                table.Cell().Background(Shade);
            });

            if (s.Rows.Count == 0)
                column.Item().PaddingTop(6).Text($"{s.Year} yılında hareket yok.").FontColor(Muted);

            column.Item().PaddingTop(10).AlignRight().Border(0.75f).BorderColor(Navy).PaddingVertical(6).PaddingHorizontal(10)
                .Text(t =>
                {
                    t.Span("Kapanış bakiyesi: ").FontColor(Muted);
                    t.Span($"{Balance(s.ClosingBalance)} TL").Bold().FontSize(10).FontColor(Navy);
                });
            column.Item().PaddingTop(6).AlignRight().Text("(B) cari borçlu · (A) cari alacaklı").FontSize(7.5f).FontColor(Muted);
        });
    }

    private static string Join(string? a, string? b, string separator) =>
        string.Join(separator, new[] { a, b }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()));
}
