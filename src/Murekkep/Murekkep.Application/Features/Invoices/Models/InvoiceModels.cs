using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Invoices.Models;

/// <summary>
/// İstemcinin gönderdiği kalem. Tutarlar (brüt, iskonto, KDV, toplam) burada yoktur: sunucu hesaplar;
/// istemcinin hesapladığı toplamlar dikkate alınmaz.
/// </summary>
public sealed record InvoiceLineInputModel(
    string Description,
    decimal Quantity,
    string? UnitCode,
    string? UnitName,
    decimal UnitPrice,
    DiscountType DiscountType,
    decimal DiscountValue,
    int VatRate);

/// <summary>Faturanın kullanıcı tarafından girilen alanları (oluştur ve güncelle ortak).</summary>
public interface IInvoiceInfo
{
    Guid CariId { get; }
    InvoiceDirection Direction { get; }
    InvoiceKind Kind { get; }
    string InvoiceNo { get; }
    Guid? Ettn { get; }
    DateOnly InvoiceDate { get; }
    DateOnly? DueDate { get; }
    int? WithholdingTenths { get; }
    IReadOnlyList<InvoiceLineInputModel> Lines { get; }
}

/// <summary>Fatura ile birlikte yeni cari açılabilen istek (XML'den giriş, K-075).</summary>
public interface IMayCreateCari
{
    CariInputModel? NewCari { get; }
}

public sealed record InvoiceLineDto(
    Guid Id,
    int LineNo,
    string Description,
    decimal Quantity,
    string? UnitCode,
    string UnitName,
    decimal UnitPrice,
    DiscountType DiscountType,
    decimal DiscountValue,
    int VatRate,
    decimal GrossAmount,
    decimal DiscountAmount,
    decimal NetAmount,
    decimal VatAmount,
    decimal LineTotal);

public sealed record InvoiceNoteDto(Guid Id, string Text, string AuthorName, DateTime CreatedAt);

public sealed record VatBreakdownDto(int VatRate, decimal NetAmount, decimal VatAmount);

public sealed record OfficialPdfDto(string FileName, long Size, DateTime UploadedAt);

public sealed record InvoiceDto(
    Guid Id,
    Guid CariId,
    string CariTitle,
    InvoiceDirection Direction,
    InvoiceKind Kind,
    InvoiceSource Source,
    string InvoiceNo,
    Guid? Ettn,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    int? WithholdingTenths,
    decimal GrossTotal,
    decimal DiscountTotal,
    decimal NetTotal,
    decimal VatTotal,
    decimal GrandTotal,
    decimal WithholdingAmount,
    decimal PayableTotal,
    string Currency,
    DebitCredit DebitCredit,
    IReadOnlyList<InvoiceLineDto> Lines,
    IReadOnlyList<VatBreakdownDto> VatBreakdown,
    IReadOnlyList<InvoiceNoteDto> Notes,
    OfficialPdfDto? OfficialPdf,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record InvoiceListItemDto(
    Guid Id,
    InvoiceDirection Direction,
    InvoiceKind Kind,
    string InvoiceNo,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    Guid CariId,
    string CariTitle,
    decimal GrandTotal,
    decimal PayableTotal,
    bool HasOfficialPdf);

/// <summary>İndirilecek resmi PDF. Akışı çağıran (controller) kapatır.</summary>
public sealed record OfficialPdfContent(Stream Content, string FileName, string ContentType);
