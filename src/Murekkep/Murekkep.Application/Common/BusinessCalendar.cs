namespace Murekkep.Application.Common;

/// <summary>İş tarihi Europe/Istanbul saat dilimindedir (CLAUDE.md).</summary>
public static class BusinessCalendar
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    /// <summary>Şu an, Europe/Istanbul yerel saati (belgelerdeki "üretim zamanı" için).</summary>
    public static DateTime Now(TimeProvider timeProvider) =>
        TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), Istanbul).DateTime;

    public static DateOnly Today(TimeProvider timeProvider) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), Istanbul).DateTime);

    /// <summary>Bugünün (Europe/Istanbul) başlangıcı, UTC olarak (günlük sınırlar için).</summary>
    public static DateTime StartOfTodayUtc(TimeProvider timeProvider) =>
        TimeZoneInfo.ConvertTimeToUtc(Today(timeProvider).ToDateTime(TimeOnly.MinValue), Istanbul);
}
