using Core.Domain.Entities;
using Murekkep.Domain.Common;
using Murekkep.Domain.Enums;
using Murekkep.Domain.ValueObjects;

namespace Murekkep.Domain.Entities;

/// <summary>
/// Carinin bir yıla açılış bakiyesi (02-MIMARI.md §7). <see cref="Year"/> devrin açılış yılıdır (ör. 2027 devri =
/// 2026 sonu bakiyesi). Hesaplanan devir bakiyeye ayrıca eklenmez (önceki hareketlerin toplamıdır); elle girilen
/// devir carinin hareketlerine <c>Devir</c> hareketi olarak da yazılır (<see cref="TransactionId"/>).
/// </summary>
public class CarryOver : Entity<Guid>, ITenantEntity
{
    public Guid CompanyId { get; set; }
    public Guid CariId { get; set; }
    public int Year { get; set; }

    public decimal Amount { get; set; }
    public string Currency { get; set; } = Money.Try;
    public decimal ExchangeRate { get; set; } = 1m;
    public decimal AmountTry { get; set; }
    public DebitCredit DebitCredit { get; set; }

    public CarryOverSource Source { get; set; }

    /// <summary>Önceki yıla hareket eklendi/değişti/silindi; "Yeniden hesapla" gerekir (K-065).</summary>
    public bool IsStale { get; set; }

    /// <summary>Hesaplanan devirde son hesaplama zamanı (UTC).</summary>
    public DateTime? CalculatedAt { get; set; }

    /// <summary>Elle girilen devrin cari hareketi.</summary>
    public Guid? TransactionId { get; set; }
}

/// <summary>Şirketin bir yıl için "Devir yap" kaydı: devir yapıldı mı, güncel mi (K-037, K-065).</summary>
public class CarryOverRun : Entity<Guid>, ITenantEntity
{
    public Guid CompanyId { get; set; }
    public int Year { get; set; }
    public DateTime RunAt { get; set; }
    public bool IsStale { get; set; }
}
