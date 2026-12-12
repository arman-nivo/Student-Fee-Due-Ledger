namespace StudentFeeLedger.Api.Time;

/// <summary>
/// Bangladesh has observed a fixed UTC+06:00 offset with no daylight saving since 2009,
/// so a fixed offset is exact and independent of the server's own timezone.
/// </summary>
public static class DhakaTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(6);

    public const string TimeZoneId = "Asia/Dhaka";

    public static DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public static DateTimeOffset ToDhaka(DateTimeOffset instant) => instant.ToOffset(Offset);

    public static DateOnly TodayDhaka() => DateOnly.FromDateTime(ToDhaka(DateTimeOffset.UtcNow).Date);

    /// <summary>Start of the given Bangladesh calendar day as a UTC instant.</summary>
    public static DateTimeOffset StartOfDayUtc(DateOnly day) =>
        new DateTimeOffset(day.Year, day.Month, day.Day, 0, 0, 0, Offset).ToUniversalTime();

    /// <summary>Exclusive end of the given Bangladesh calendar day as a UTC instant.</summary>
    public static DateTimeOffset EndOfDayUtc(DateOnly day) => StartOfDayUtc(day).AddDays(1);

    /// <summary>Bangladesh calendar day of an instant.</summary>
    public static DateOnly DayOf(DateTimeOffset instant) => DateOnly.FromDateTime(ToDhaka(instant).Date);

    public static bool TryParseDate(string? value, out DateOnly day)
    {
        day = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        return DateOnly.TryParse(value.Trim(), out day);
    }
}
