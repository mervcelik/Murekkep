using Murekkep.Domain.Enums;

namespace Murekkep.Application.Services.ReadServices;

/// <summary>Ekstre için salt okunur sorgular (Persistence). Kiracı filtresi uygulanır.</summary>
public interface IStatementReadService
{
    /// <summary>Carinin yıl başı (Y-01-01) öncesi bakiyesi ve yıl içindeki hareketleri, tarih sırasıyla.</summary>
    Task<StatementSource> GetSourceAsync(Guid cariId, int year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Toplu ekstreye girecek cariler (K-069): yıl içinde hareketi olan veya yıla devreden (yıl başı bakiyesi sıfır
    /// olmayan) cariler, ünvan sırasıyla.
    /// </summary>
    Task<IReadOnlyList<Guid>> GetCariIdsWithActivityAsync(int year, CancellationToken cancellationToken = default);
}

public sealed record StatementSource(decimal OpeningBalance, IReadOnlyList<StatementSourceRow> Rows);

public sealed record StatementSourceRow(
    Guid Id,
    DateOnly Date,
    TransactionType Type,
    TransactionSourceType SourceType,
    string? DocumentNo,
    string? InstrumentNumber,
    string? Description,
    DateOnly? DueDate,
    DebitCredit DebitCredit,
    decimal AmountTry);
