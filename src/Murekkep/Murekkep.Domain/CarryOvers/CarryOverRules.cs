using Murekkep.Domain.Enums;

namespace Murekkep.Domain.CarryOvers;

/// <summary>Devir kuralları (01-PROJE-TANIMI.md §7). Mali yıl takvim yılıdır.</summary>
public static class CarryOverRules
{
    public const int MinYear = 2000;

    /// <summary>Devrin tarihi: açılış yılının ilk günü.</summary>
    public static DateOnly OpeningDate(int year) => new(year, 1, 1);

    /// <summary>
    /// Yıl sonu bakiyesinden devir yönü: pozitif → Borç (cari borçlu), negatif → Alacak; sıfırsa devir yazılmaz (K-066).
    /// </summary>
    public static DebitCredit? DebitCreditOf(decimal balance) =>
        balance > 0 ? DebitCredit.Debit : balance < 0 ? DebitCredit.Credit : null;

    /// <summary>Bu tarihteki bir hareket değişikliği bu yılın devrini etkiler mi (hareket devir yılından önce mi).</summary>
    public static bool IsAffectedBy(int carryOverYear, DateOnly transactionDate) => transactionDate.Year < carryOverYear;
}
