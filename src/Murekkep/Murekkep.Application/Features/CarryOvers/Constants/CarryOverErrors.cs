namespace Murekkep.Application.Features.CarryOvers.Constants;

/// <summary>Devir özelliğinin makine okunur hata kodları.</summary>
public static class CarryOverErrors
{
    /// <summary>Elle devir sadece önceki yıl verisi olmayan cariye girilir; öncesinde hareket/devir varsa "Devir yap" kullanılır.</summary>
    public const string HasPriorData = "CARRY_OVER_HAS_PRIOR_DATA";

    /// <summary>Hesaplanan devir elle silinemez/değiştirilemez.</summary>
    public const string NotManual = "CARRY_OVER_NOT_MANUAL";

    public const string NotFoundMessage = "Devir kaydı bulunamadı.";
    public const string Description = "Devir (açılış)";
}
