namespace Murekkep.Domain.ValueObjects;

/// <summary>
/// Tutar + para birimi (02-MIMARI.md §5). v1'de her şey TRY'dir (K-033) ama farklı para birimleri yanlışlıkla
/// toplanamasın diye toplama/çıkarma para birimini kontrol eder.
/// </summary>
public readonly record struct Money(decimal Amount, string Currency)
{
    public const string Try = "TRY";

    public static Money Zero(string currency = Try) => new(0m, currency);

    public static Money TryAmount(decimal amount) => new(amount, Try);

    public static Money operator +(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return left with { Amount = left.Amount + right.Amount };
    }

    public static Money operator -(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return left with { Amount = left.Amount - right.Amount };
    }

    /// <summary>2 haneye, yarım değerler sıfırdan uzağa yuvarlar (CLAUDE.md para kuralı).</summary>
    public Money Round() => this with { Amount = RoundAmount(Amount) };

    public static decimal RoundAmount(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    private static void EnsureSameCurrency(Money left, Money right)
    {
        if (!string.Equals(left.Currency, right.Currency, StringComparison.Ordinal))
            throw new InvalidOperationException($"Farklı para birimleri toplanamaz: {left.Currency} ve {right.Currency}.");
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
