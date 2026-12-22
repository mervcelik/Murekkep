using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Features.Reports.Services;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Features.Statements.Services;

namespace Murekkep.Application.Features.Statements.Queries.GetCariStatementExcel;

/// <summary>Carinin yıllık ekstresi Excel olarak (K-071); PDF ile aynı veri modeli.</summary>
public sealed record GetCariStatementExcelQuery(Guid CariId, int Year) : IRequest<FileContent>
{
    internal sealed class Handler(StatementService statements, ReportService reports) : IRequestHandler<GetCariStatementExcelQuery, FileContent>
    {
        public async Task<FileContent> Handle(GetCariStatementExcelQuery request, CancellationToken cancellationToken)
        {
            var company = await statements.GetCompanyAsync(cancellationToken);
            var s = await statements.BuildAsync(company, request.CariId, request.Year, cancellationToken);

            var rows = new List<IReadOnlyList<object?>>
            {
                new object?[] { s.PeriodStart, null, "Devir", "Önceki dönemden devir", null,
                    s.OpeningBalance > 0 ? s.OpeningBalance : 0m, s.OpeningBalance < 0 ? -s.OpeningBalance : 0m,
                    Math.Abs(s.OpeningBalance), Side(s.OpeningBalance) },
            };
            rows.AddRange(s.Rows.Select(r => (IReadOnlyList<object?>)
            [
                r.Date, r.DocumentNo, r.TypeLabel, r.Description, r.DueDate, r.Debit, r.Credit, Math.Abs(r.Balance), Side(r.Balance),
            ]));

            var sheet = new ReportSheet(
                $"Cari Hesap Ekstresi — {s.Year}",
                [
                    $"{s.Company.Title} · VKN/TCKN {s.Company.TaxNumber}",
                    $"Cari: {s.Cari.Title} · VKN/TCKN {s.Cari.TaxNumber}",
                    $"Dönem: {ReportLabels.Range(s.PeriodStart, s.PeriodEnd)}",
                    $"Kapanış bakiyesi: {ReportLabels.Money(Math.Abs(s.ClosingBalance))} {(s.ClosingBalance == 0 ? "" : "(" + Side(s.ClosingBalance) + ")")}".TrimEnd(),
                    "B: cari bize borçlu · A: cari bizden alacaklı",
                ],
                [
                    new("Tarih", ReportColumnType.Date),
                    new("Belge no", ReportColumnType.Text),
                    new("Tür", ReportColumnType.Text),
                    new("Açıklama", ReportColumnType.Text),
                    new("Vade", ReportColumnType.Date),
                    new("Borç (TL)", ReportColumnType.Money),
                    new("Alacak (TL)", ReportColumnType.Money),
                    new("Bakiye (TL)", ReportColumnType.Money),
                    new("B/A", ReportColumnType.Text),
                ],
                rows,
                ["Toplam", null, null, null, null, s.TotalDebit, s.TotalCredit, Math.Abs(s.ClosingBalance), Side(s.ClosingBalance)]);

            return reports.ToExcel(sheet, StatementBuilder.FileStem(s.Cari.Title, request.Year));
        }

        private static string Side(decimal balance) => balance > 0 ? "B" : balance < 0 ? "A" : "";
    }
}

public sealed class GetCariStatementExcelQueryValidator : AbstractValidator<GetCariStatementExcelQuery>
{
    public GetCariStatementExcelQueryValidator(StatementService statements) =>
        RuleFor(x => x.Year)
            .InclusiveBetween(StatementService.MinYear, statements.MaxYear)
            .WithMessage($"Yıl {StatementService.MinYear} ile {statements.MaxYear} arasında olmalı.");
}
