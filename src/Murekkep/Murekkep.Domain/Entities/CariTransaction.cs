using Core.Domain.Entities;
using Murekkep.Domain.Common;
using Murekkep.Domain.Enums;
using Murekkep.Domain.ValueObjects;

namespace Murekkep.Domain.Entities;

/// <summary>
/// Cari hesap hareketi (02-MIMARI.md §6). Bakiye her zaman hareketlerden hesaplanır: Σ Borç − Σ Alacak.
/// Faturaya bağlı hareket faturayla birlikte oluşur, güncellenir ve silinir.
/// </summary>
public class CariTransaction : Entity<Guid>, ITenantEntity
{
    public const int DocumentNoMaxLength = 50;
    public const int DescriptionMaxLength = 500;

    public Guid CompanyId { get; set; }
    public Guid CariId { get; set; }

    public TransactionType Type { get; set; }
    public DateOnly Date { get; set; }
    public DateOnly? DueDate { get; set; }
    public string? DocumentNo { get; set; }
    public string? Description { get; set; }
    public DebitCredit DebitCredit { get; set; }

    public decimal Amount { get; set; }
    public string Currency { get; set; } = Money.Try;
    public decimal ExchangeRate { get; set; } = 1m;
    public decimal AmountTry { get; set; }

    public TransactionSourceType SourceType { get; set; }
    public Guid SourceId { get; set; }

    /// <summary>Sadece tahsilat ve ödemede (K-064).</summary>
    public PaymentMethod? PaymentMethod { get; set; }

    /// <summary>Sadece çek ve senette; ayrı tabloda, hareketle 1-1 (02-MIMARI.md §6).</summary>
    public TransactionInstrument? Instrument { get; set; }
}

/// <summary>
/// Çek/senet bilgisi (K-035, sade): no, banka, şube, keşideci/borçlu. Vade hareketin <c>DueDate</c> alanındadır.
/// Portföy/durum takibi yoktur.
/// </summary>
public class TransactionInstrument
{
    public const int NumberMaxLength = 50;
    public const int BankMaxLength = 100;
    public const int BranchMaxLength = 100;
    public const int PartyMaxLength = 200;

    public string Number { get; set; } = string.Empty;
    public string? BankName { get; set; }
    public string? BranchName { get; set; }

    /// <summary>Alınan çekte keşideci, alınan senette borçlu.</summary>
    public string? PartyName { get; set; }
}
