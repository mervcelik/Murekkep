using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Services.ReadServices;
using Murekkep.Domain.Enums;
using Murekkep.Persistence.Contexts;

namespace Murekkep.Persistence.ReadServices;

/// <summary>Ekstre sorguları; salt okunur, projeksiyonla. Kiracı ve silinmiş kayıt filtreleri uygulanır.</summary>
public sealed class StatementReadService(AppDbContext context) : IStatementReadService
{
    public async Task<StatementSource> GetSourceAsync(Guid cariId, int year, CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, 1, 1);
        var end = new DateOnly(year + 1, 1, 1);
        var transactions = context.CariTransactions.AsNoTracking().Where(t => t.CariId == cariId);

        var opening = await transactions
            .Where(t => t.Date < start)
            .SumAsync(t => t.DebitCredit == DebitCredit.Debit ? t.AmountTry : -t.AmountTry, cancellationToken);

        var rows = await transactions
            .Where(t => t.Date >= start && t.Date < end)
            .OrderBy(t => t.Date).ThenBy(t => t.CreatedAt).ThenBy(t => t.Id)
            .Select(t => new StatementSourceRow(
                t.Id, t.Date, t.Type, t.SourceType, t.DocumentNo,
                t.Instrument != null ? t.Instrument.Number : null,
                t.Description, t.DueDate, t.DebitCredit, t.AmountTry))
            .ToListAsync(cancellationToken);

        return new StatementSource(opening, rows);
    }

    public async Task<IReadOnlyList<Guid>> GetCariIdsWithActivityAsync(int year, CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, 1, 1);
        var end = new DateOnly(year + 1, 1, 1);
        var transactions = context.CariTransactions.AsNoTracking();

        var inYear = transactions.Where(t => t.Date >= start && t.Date < end).Select(t => t.CariId);
        var carried = transactions
            .Where(t => t.Date < start)
            .GroupBy(t => t.CariId)
            .Where(g => g.Sum(t => t.DebitCredit == DebitCredit.Debit ? t.AmountTry : -t.AmountTry) != 0)
            .Select(g => g.Key);
        var ids = inYear.Union(carried);

        return await context.Cariler.AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .OrderBy(c => c.Title).ThenBy(c => c.Id)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);
    }
}
