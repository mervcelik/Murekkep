using Core.Application.Rules;
using Core.CrossCuttingConcerns.Exceptions;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.Invoices.Constants;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Invoices.Rules;

/// <summary>
/// Fatura iş kuralları. Sorgular kiracı filtresinden geçer: başka şirketin faturası/carisi "bulunamadı" (404) olur.
/// </summary>
public sealed class InvoiceBusinessRules(
    IInvoiceRepository invoices,
    ICariRepository cariler,
    ICariTransactionRepository transactions) : BaseBusinessRules
{
    /// <summary>Faturayı kalemleri, notları ve resmi PDF bilgisiyle getirir.</summary>
    public async Task<Invoice> GetWithDetailsAsync(Guid id, bool tracking, CancellationToken cancellationToken) =>
        EnsureExists(await invoices.GetAsync(
                i => i.Id == id,
                include: q => q.Include(i => i.Lines).Include(i => i.Notes).Include(i => i.OfficialPdfFile!),
                enableTracking: tracking,
                cancellationToken: cancellationToken),
            InvoiceErrors.NotFoundMessage);

    public async Task<Invoice> GetAsync(Guid id, CancellationToken cancellationToken) =>
        EnsureExists(await invoices.GetAsync(i => i.Id == id, enableTracking: true, cancellationToken: cancellationToken),
            InvoiceErrors.NotFoundMessage);

    /// <summary>Cari bu şirkette olmalı. Başka şirketin carisi alan hatası olarak döner (varlığı sızdırılmaz).</summary>
    public async Task<Cari> EnsureCariExistsAsync(Guid cariId, CancellationToken cancellationToken) =>
        await cariler.GetAsync(c => c.Id == cariId, enableTracking: false, cancellationToken: cancellationToken)
        ?? throw new ValidationException(nameof(IInvoiceInfo.CariId).ToCamelCase(), "Cari bulunamadı.");

    /// <summary>Aynı şirkette aynı yönde aynı fatura numarası olamaz (silinmişler hariç, K-059).</summary>
    public async Task EnsureInvoiceNoUniqueAsync(InvoiceDirection direction, string invoiceNo, Guid? exceptId, CancellationToken cancellationToken)
    {
        var normalized = invoiceNo.Trim();
        if (await invoices.AnyAsync(i => i.Direction == direction && i.InvoiceNo == normalized && i.Id != exceptId, cancellationToken: cancellationToken))
            throw new ConflictException(InvoiceErrors.InvoiceNoExists, "Bu numarayla kayıtlı bir fatura zaten var.");
    }

    public async Task EnsureEttnUniqueAsync(Guid? ettn, Guid? exceptId, CancellationToken cancellationToken)
    {
        if (ettn is null) return;
        if (await invoices.AnyAsync(i => i.Ettn == ettn && i.Id != exceptId, cancellationToken: cancellationToken))
            throw new ConflictException(InvoiceErrors.EttnExists, "Bu ETTN ile kayıtlı bir fatura zaten var.");
    }

    public async Task EnsureUniqueAsync(IInvoiceInfo info, Guid? exceptId, CancellationToken cancellationToken)
    {
        await EnsureInvoiceNoUniqueAsync(info.Direction, info.InvoiceNo, exceptId, cancellationToken);
        await EnsureEttnUniqueAsync(info.Ettn, exceptId, cancellationToken);
    }

    /// <summary>
    /// Faturaya bağlı cari hareketi oluşturur veya günceller (tutar = ödenecek tutar, yön faturanın yönünden).
    /// Çağıran istek <c>ITransactionalRequest</c> olmalı: fatura ve hareket birlikte kaydedilir.
    /// </summary>
    public async Task SyncTransactionAsync(Invoice invoice, CancellationToken cancellationToken)
    {
        var existing = await FindTransactionAsync(invoice.Id, cancellationToken);
        var transaction = existing ?? new CariTransaction
        {
            Id = Guid.CreateVersion7(),
            SourceType = TransactionSourceType.Invoice,
            SourceId = invoice.Id,
        };

        transaction.CariId = invoice.CariId;
        transaction.Type = Domain.Invoices.InvoiceRules.TransactionTypeOf(invoice.Direction, invoice.Kind);
        transaction.Date = invoice.InvoiceDate;
        transaction.DueDate = invoice.DueDate;
        transaction.DocumentNo = invoice.InvoiceNo;
        transaction.Description = DescriptionOf(invoice);
        transaction.DebitCredit = invoice.DebitCredit;
        transaction.Amount = invoice.PayableTotal;
        transaction.Currency = invoice.Currency;
        transaction.ExchangeRate = invoice.ExchangeRate;
        transaction.AmountTry = invoice.PayableTotalTry;

        if (existing is null) await transactions.AddAsync(transaction, cancellationToken);
        else await transactions.UpdateAsync(transaction, cancellationToken);
    }

    public async Task DeleteTransactionAsync(Guid invoiceId, CancellationToken cancellationToken)
    {
        if (await FindTransactionAsync(invoiceId, cancellationToken) is { } transaction)
            await transactions.DeleteAsync(transaction, cancellationToken: cancellationToken);
    }

    private Task<CariTransaction?> FindTransactionAsync(Guid invoiceId, CancellationToken cancellationToken) =>
        transactions.GetAsync(
            t => t.SourceType == TransactionSourceType.Invoice && t.SourceId == invoiceId,
            enableTracking: true,
            cancellationToken: cancellationToken);

    public static string DescriptionOf(Invoice invoice) => (invoice.Direction, invoice.Kind) switch
    {
        (InvoiceDirection.Sales, InvoiceKind.Normal) => "Satış faturası",
        (InvoiceDirection.Sales, InvoiceKind.Return) => "Satış iade faturası",
        (InvoiceDirection.Purchase, InvoiceKind.Normal) => "Alış faturası",
        _ => "Alış iade faturası",
    };
}

internal static class StringCaseExtensions
{
    public static string ToCamelCase(this string value) =>
        string.IsNullOrEmpty(value) ? value : char.ToLowerInvariant(value[0]) + value[1..];
}
