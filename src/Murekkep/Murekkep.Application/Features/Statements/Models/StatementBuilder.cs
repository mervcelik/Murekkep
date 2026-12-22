using Murekkep.Application.Services.ReadServices;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Transactions;

namespace Murekkep.Application.Features.Statements.Models;

/// <summary>
/// Ekstre veri modelini hesaplar (saf; PDF ve veritabanından bağımsız test edilir).
/// Devir satırı = yıl başı öncesi tüm hareketlerin bakiyesi + yıl içindeki elle devir hareketleri. Bu değer, devir güncel
/// olduğunda hesaplanan devirle (Faz 5) aynıdır; devir yapılmamış veya güncel değilse bile ekstre doğru kalır.
/// </summary>
public static class StatementBuilder
{
    public static StatementDto Build(StatementCompanyDto company, StatementCariDto cari, int year, StatementSource source)
    {
        var opening = source.OpeningBalance + source.Rows
            .Where(r => r.SourceType == TransactionSourceType.CarryOver)
            .Sum(r => TransactionRules.Signed(r.DebitCredit, r.AmountTry));

        var balance = opening;
        var rows = new List<StatementRowDto>();
        foreach (var r in source.Rows.Where(r => r.SourceType != TransactionSourceType.CarryOver))
        {
            balance += TransactionRules.Signed(r.DebitCredit, r.AmountTry);
            rows.Add(new StatementRowDto(
                r.Id,
                r.Date,
                r.DocumentNo ?? r.InstrumentNumber,
                r.Type,
                TransactionTypeLabels.Of(r.Type),
                // Fatura hareketinin açıklaması türünü tekrar eder; sadece elle girilen hareketlerde gösterilir.
                r.SourceType == TransactionSourceType.Manual ? r.Description : null,
                r.DueDate,
                r.DebitCredit == DebitCredit.Debit ? r.AmountTry : 0m,
                r.DebitCredit == DebitCredit.Credit ? r.AmountTry : 0m,
                balance));
        }

        var totalDebit = Math.Max(opening, 0m) + rows.Sum(r => r.Debit);
        var totalCredit = Math.Max(-opening, 0m) + rows.Sum(r => r.Credit);
        return new StatementDto(company, cari, year, new DateOnly(year, 1, 1), new DateOnly(year, 12, 31),
            opening, rows, totalDebit, totalCredit, totalDebit - totalCredit);
    }

    /// <summary>İndirilen dosya adı (uzantısız): "Ekstre-2026-Deniz-Gida-Ltd".</summary>
    public static string FileStem(string cariTitle, int year) =>
        $"Ekstre-{year}-{Domain.Files.FileNames.Slug(cariTitle, "cari")}";
}
