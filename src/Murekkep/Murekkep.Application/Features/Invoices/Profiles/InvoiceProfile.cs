using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Invoices;

namespace Murekkep.Application.Features.Invoices.Profiles;

/// <summary>Fatura → DTO dönüşümü. Kalem ve not sırası sabittir; KDV dökümü kalemlerden hesaplanır.</summary>
public static class InvoiceMapping
{
    public static InvoiceDto ToDto(this Invoice invoice, string cariTitle)
    {
        var lines = invoice.Lines.OrderBy(l => l.LineNo).ToList();
        var breakdown = InvoiceCalculator.Calculate(
                lines.Select(l => new InvoiceLineInput(l.Quantity, l.UnitPrice, l.DiscountType, l.DiscountValue, l.VatRate)).ToList(),
                invoice.WithholdingTenths)
            .VatBreakdown
            .Select(v => new VatBreakdownDto(v.VatRate, v.NetAmount, v.VatAmount))
            .ToList();

        return new InvoiceDto(
            invoice.Id,
            invoice.CariId,
            cariTitle,
            invoice.Direction,
            invoice.Kind,
            invoice.Source,
            invoice.InvoiceNo,
            invoice.Ettn,
            invoice.InvoiceDate,
            invoice.DueDate,
            invoice.WithholdingTenths,
            invoice.GrossTotal,
            invoice.DiscountTotal,
            invoice.NetTotal,
            invoice.VatTotal,
            invoice.GrandTotal,
            invoice.WithholdingAmount,
            invoice.PayableTotal,
            invoice.Currency,
            invoice.DebitCredit,
            lines.Select(l => new InvoiceLineDto(
                l.Id, l.LineNo, l.Description, l.Quantity, l.UnitCode, l.UnitName, l.UnitPrice, l.DiscountType,
                l.DiscountValue, l.VatRate, l.GrossAmount, l.DiscountAmount, l.NetAmount, l.VatAmount, l.LineTotal)).ToList(),
            breakdown,
            invoice.Notes.Where(n => n.DeletedAt is null).OrderBy(n => n.CreatedAt)
                .Select(n => new InvoiceNoteDto(n.Id, n.Text, n.AuthorName, n.CreatedAt)).ToList(),
            invoice.OfficialPdfFile is { } file ? new OfficialPdfDto(file.FileName, file.Size, file.CreatedAt) : null,
            invoice.CreatedAt,
            invoice.UpdatedAt);
    }
}
