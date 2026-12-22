namespace Murekkep.Domain.ValueObjects;

/// <summary>
/// Vergi kimlik numarası (VKN, 10 hane — tüzel kişi) ve T.C. kimlik numarası (TCKN, 11 hane — şahıs)
/// kontrol hanesi doğrulaması.
/// </summary>
public static class TaxNumber
{
    public const int VknLength = 10;
    public const int TcknLength = 11;

    /// <summary>VKN veya TCKN olarak geçerli mi?</summary>
    public static bool IsValid(string? value) => IsValidVkn(value) || IsValidTckn(value);

    public static bool IsValidVkn(string? value)
    {
        if (!IsDigits(value, VknLength)) return false;

        var sum = 0;
        for (var i = 0; i < 9; i++)
        {
            var digit = value![i] - '0';
            var tmp = (digit + 9 - i) % 10;
            if (tmp == 0) continue;

            var weighted = tmp * (1 << (9 - i)) % 9;
            sum += weighted == 0 ? 9 : weighted;
        }

        var check = (10 - sum % 10) % 10;
        return value![9] - '0' == check;
    }

    public static bool IsValidTckn(string? value)
    {
        if (!IsDigits(value, TcknLength) || value![0] == '0') return false;

        var d = value.Select(c => c - '0').ToArray();
        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];

        var tenth = ((odd * 7 - even) % 10 + 10) % 10;
        if (d[9] != tenth) return false;

        var eleventh = d.Take(10).Sum() % 10;
        return d[10] == eleventh;
    }

    private static bool IsDigits(string? value, int length) =>
        value is not null && value.Length == length && value.All(char.IsAsciiDigit);
}
