using Core.CrossCuttingConcerns.Exceptions;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Features.Mail.Constants;
using Murekkep.Application.Features.Mail.Templates;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Features.Statements.Services;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Mail.Rules;

/// <summary>Mailin konusu olan kayıt: yer tutucu değerleri, varsayılan alıcılar ve ek.</summary>
public sealed record MailSource(
    IReadOnlyDictionary<string, string> Values,
    IReadOnlyList<string> DefaultTo,
    string AttachmentName,
    Guid? InvoiceId,
    string? InvoiceNo,
    Guid CariId,
    string CariTitle,
    int? Year);

/// <summary>Fatura ve ekstre maillerinin verisi ve ekleri (taslak, kuyruğa alma ve gönderim ortak kullanır).</summary>
public sealed class MailSources(
    InvoiceBusinessRules invoiceRules,
    StatementService statements,
    ICariRepository cariler,
    IFileStorage storage)
{
    public const string LogoContentId = "sirket-logo";

    /// <summary>Resmi PDF'siz fatura için <c>422 OFFICIAL_PDF_REQUIRED</c> (K-024).</summary>
    public async Task<MailSource> InvoiceAsync(Company company, Guid invoiceId, CancellationToken cancellationToken)
    {
        var invoice = await invoiceRules.GetWithDetailsAsync(invoiceId, tracking: false, cancellationToken);
        var file = invoice.OfficialPdfFile
            ?? throw new BusinessException(MailErrors.OfficialPdfRequired, MailErrors.OfficialPdfRequiredMessage, MailErrors.UnprocessableStatus);
        var cari = await cariler.GetAsync(c => c.Id == invoice.CariId, enableTracking: false, cancellationToken: cancellationToken);
        var cariTitle = cari?.Title ?? string.Empty;
        return new MailSource(MailValues.ForInvoice(company, invoice, cariTitle), MailBusinessRules.SplitAddresses(cari?.Email),
            file.FileName, invoice.Id, invoice.InvoiceNo, invoice.CariId, cariTitle, null);
    }

    public async Task<MailSource> StatementAsync(Company company, Guid cariId, int year, CancellationToken cancellationToken)
    {
        var cari = await cariler.GetAsync(c => c.Id == cariId, enableTracking: false, cancellationToken: cancellationToken)
            ?? throw new NotFoundException("Cari bulunamadı.");
        var statement = await statements.BuildAsync(company, cariId, year, cancellationToken);
        return new MailSource(MailValues.ForStatement(company, cari.Title, year, statement.ClosingBalance),
            MailBusinessRules.SplitAddresses(cari.Email), StatementBuilder.FileStem(cari.Title, year) + ".pdf", null, null, cari.Id,
            cari.Title, year);
    }

    /// <summary>Faturanın resmi PDF'i, olduğu gibi (bayt bayt).</summary>
    public async Task<OutgoingAttachment> OfficialPdfAsync(Guid invoiceId, CancellationToken cancellationToken)
    {
        var invoice = await invoiceRules.GetWithDetailsAsync(invoiceId, tracking: false, cancellationToken);
        var file = invoice.OfficialPdfFile
            ?? throw new MailDeliveryException("Faturanın resmi PDF'i kaldırılmış; mail gönderilemedi.", isTransient: false);
        try
        {
            await using var stream = await storage.OpenReadAsync(file.Path, cancellationToken);
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, cancellationToken);
            return new OutgoingAttachment(file.FileName, file.ContentType, buffer.ToArray());
        }
        catch (FileNotFoundException ex)
        {
            throw new MailDeliveryException("Resmi PDF dosyası bulunamadı; mail gönderilemedi.", isTransient: false, ex);
        }
    }

    /// <summary>Ekstre PDF'i gönderim anındaki hareketlerle üretilir.</summary>
    public async Task<OutgoingAttachment> StatementPdfAsync(Company company, Guid cariId, int year, CancellationToken cancellationToken)
    {
        var statement = await statements.BuildAsync(company, cariId, year, cancellationToken);
        var logo = await statements.LoadLogoAsync(company, cancellationToken);
        var pdf = statements.RenderPdf(statement, logo);
        return new OutgoingAttachment(StatementBuilder.FileStem(statement.Cari.Title, year) + ".pdf", StatementService.PdfContentType, pdf);
    }

    /// <summary>Şirket logosu gömülü resim olarak; logo yoksa null.</summary>
    public async Task<OutgoingInlineImage?> LogoAsync(Company company, CancellationToken cancellationToken)
    {
        var logo = await statements.LoadLogoAsync(company, cancellationToken);
        if (logo is null) return null;
        var isPng = logo.Length > 3 && logo[0] == 0x89 && logo[1] == 0x50 && logo[2] == 0x4E && logo[3] == 0x47;
        return new OutgoingInlineImage(LogoContentId, isPng ? "image/png" : "image/jpeg", logo);
    }
}
