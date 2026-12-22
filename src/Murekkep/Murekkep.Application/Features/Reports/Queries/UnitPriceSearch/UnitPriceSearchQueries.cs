using System.Globalization;
using Core.Application.Requests;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Features.Reports.Services;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.ReadServices;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Files;

namespace Murekkep.Application.Features.Reports.Queries.UnitPriceSearch;

/// <summary>
/// Birim fiyat arama (01-PROJE-TANIMI.md §9, K-072): fatura kalemlerinde ürün/hizmet adı "içerir" araması, Türkçe
/// büyük/küçük harf duyarsız (normalize <c>SearchText</c> kolonu). En yeni fatura önce.
/// </summary>
public sealed record SearchUnitPricesQuery(
    string Q,
    InvoiceDirection? Direction = null,
    DateOnly? From = null,
    DateOnly? To = null,
    Guid? CariId = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize) : IRequest<ReportListResponse<UnitPriceRow, UnitPriceSummary>>, IUnitPriceFilterRequest
{
    public const int MinLength = 2;
    public const int MaxLength = 100;

    internal sealed class Handler(IReportReadService reports)
        : IRequestHandler<SearchUnitPricesQuery, ReportListResponse<UnitPriceRow, UnitPriceSummary>>
    {
        public async Task<ReportListResponse<UnitPriceRow, UnitPriceSummary>> Handle(SearchUnitPricesQuery request, CancellationToken cancellationToken)
        {
            var (page, summary) = await reports.SearchUnitPricesAsync(
                new UnitPriceFilter(request.Q, request.Direction, request.From, request.To, request.CariId),
                request.Page, request.PageSize, cancellationToken);
            return ReportListResponse<UnitPriceRow, UnitPriceSummary>.From(page, summary);
        }
    }
}

public sealed record ExportUnitPricesQuery(string Q, InvoiceDirection? Direction = null, DateOnly? From = null, DateOnly? To = null, Guid? CariId = null)
    : IRequest<FileContent>, IUnitPriceFilterRequest
{
    internal sealed class Handler(IReportReadService reports, ReportService service) : IRequestHandler<ExportUnitPricesQuery, FileContent>
    {
        private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        public async Task<FileContent> Handle(ExportUnitPricesQuery request, CancellationToken cancellationToken)
        {
            var (page, s) = await reports.SearchUnitPricesAsync(
                new UnitPriceFilter(request.Q, request.Direction, request.From, request.To, request.CariId),
                1, ReportService.MaxExportRows + 1, cancellationToken);
            ReportService.EnsureExportable(page.TotalCount);

            var info = new List<string> { $"Aranan: \"{request.Q.Trim()}\"" };
            if (request.Direction is { } direction) info.Add($"Yön: {ReportLabels.Direction(direction)}");
            if (request.From is not null || request.To is not null)
                info.Add($"Tarih: {(request.From is { } f ? ReportLabels.Date(f) : "…")} – {(request.To is { } t ? ReportLabels.Date(t) : "…")}");
            if (request.CariId is not null && page.Items.Count > 0) info.Add($"Cari: {page.Items[0].CariTitle}");
            info.Add($"{s.Count} kalem · En düşük: {Price(s.MinPrice)} · En yüksek: {Price(s.MaxPrice)} · " +
                     $"Ortalama: {Price(s.AveragePrice)} · Son: {Price(s.LastPrice)}" +
                     (s.LastDate is { } d ? $" ({ReportLabels.Date(d)})" : ""));
            info.Add("İstatistiklere iade faturası kalemleri katılmaz. Birim fiyatlar iskonto öncesidir.");

            var sheet = new ReportSheet(
                "Birim Fiyat Arama",
                info,
                [
                    new("Tarih", ReportColumnType.Date),
                    new("Fatura no", ReportColumnType.Text),
                    new("Yön", ReportColumnType.Text),
                    new("Tür", ReportColumnType.Text),
                    new("Cari", ReportColumnType.Text),
                    new("Ürün / hizmet", ReportColumnType.Text),
                    new("Miktar", ReportColumnType.Decimal),
                    new("Birim", ReportColumnType.Text),
                    new("Birim fiyat (TL)", ReportColumnType.Decimal),
                    new("İskonto", ReportColumnType.Text),
                    new("KDV oranı", ReportColumnType.Percent),
                ],
                page.Items.Select(r => (IReadOnlyList<object?>)
                [
                    r.InvoiceDate, r.InvoiceNo, ReportLabels.Direction(r.Direction), ReportLabels.Kind(r.Kind), r.CariTitle,
                    r.Description, r.Quantity, r.UnitName, r.UnitPrice, Discount(r.DiscountType, r.DiscountValue), r.VatRate,
                ]).ToList());

            return service.ToExcel(sheet, "Birim-Fiyat-" + FileNames.Slug(request.Q, "arama"));
        }

        private static string Price(decimal? value) => value is { } v ? v.ToString("#,##0.00##", Tr) + " TL" : "—";

        private static string? Discount(DiscountType type, decimal value) => type switch
        {
            DiscountType.Rate => "%" + value.ToString("0.##", Tr),
            DiscountType.Amount => value.ToString("#,##0.00", Tr) + " TL",
            _ => null,
        };
    }
}

public interface IUnitPriceFilterRequest
{
    string Q { get; }
    InvoiceDirection? Direction { get; }
    DateOnly? From { get; }
    DateOnly? To { get; }
}

public abstract class UnitPriceFilterValidator<T> : AbstractValidator<T> where T : IUnitPriceFilterRequest
{
    protected UnitPriceFilterValidator()
    {
        RuleFor(x => x.Q)
            .Must(q => q is not null && InvoiceLine.NormalizeSearchText(q).Length >= SearchUnitPricesQuery.MinLength)
            .WithMessage($"En az {SearchUnitPricesQuery.MinLength} karakter yazın.")
            .MaximumLength(SearchUnitPricesQuery.MaxLength);
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.To)
            .Must((x, to) => x.From is not { } from || to is not { } t || t >= from)
            .WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
    }
}

public sealed class SearchUnitPricesQueryValidator : UnitPriceFilterValidator<SearchUnitPricesQuery>
{
    public SearchUnitPricesQueryValidator() => ReportValidation.Paging(this, x => x.Page, x => x.PageSize);
}

public sealed class ExportUnitPricesQueryValidator : UnitPriceFilterValidator<ExportUnitPricesQuery>;
