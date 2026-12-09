using System.Globalization;
using System.Text.RegularExpressions;

namespace IronPulse.Api.Utils;

public static partial class DateHelper
{
    public static string ToDateString(DateTime? dt = null)
        => (dt ?? DateTime.Now).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string NowIsoLocal(DateTime? dt = null)
        => (dt ?? DateTime.Now).ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);

    public static string NowTimeHHMM(DateTime? dt = null)
        => (dt ?? DateTime.Now).ToString("HH:mm", CultureInfo.InvariantCulture);

    public static string AddDays(string dateStr, int days)
    {
        var parsed = DateOnly.ParseExact(dateStr, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        return parsed.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static int DiffDays(string fromDateStr, string toDateStr)
    {
        var from = DateOnly.ParseExact(fromDateStr, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var to = DateOnly.ParseExact(toDateStr, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        return to.DayNumber - from.DayNumber;
    }

    public static string GetWeekStartDate(string todayStr)
    {
        var d = DateOnly.ParseExact(todayStr, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var dow = (int)d.DayOfWeek; // 0 = Sunday, 1 = Monday...
        var diffToMon = dow == 0 ? -6 : 1 - dow;
        return d.AddDays(diffToMon).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static int? ComputeDurationMinutes(string? checkInTime, string? checkOutTime)
    {
        if (string.IsNullOrWhiteSpace(checkInTime) || string.IsNullOrWhiteSpace(checkOutTime))
            return null;

        if (!DateTimeOffset.TryParse(checkInTime, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var start) ||
            !DateTimeOffset.TryParse(checkOutTime, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var end) ||
            end < start)
        {
            return null;
        }

        var startMin = start.ToUnixTimeSeconds() / 60;
        var endMin = end.ToUnixTimeSeconds() / 60;
        return (int)Math.Max(1, endMin - startMin);
    }

    public static string NormalizePhone(string phone)
    {
        var trimmed = phone.Trim();
        if (trimmed.StartsWith("OAUTH-", StringComparison.OrdinalIgnoreCase))
            return trimmed;
        var cleaned = NonPhoneCharsRegex().Replace(trimmed, "");
        if (!cleaned.StartsWith('+') && cleaned.Length == 10)
            return $"+91{cleaned}";
        return cleaned;
    }

    [GeneratedRegex(@"[^\d+]")]
    private static partial Regex NonPhoneCharsRegex();
}
