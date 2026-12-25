namespace Finance.Domain.Entities;

/// <summary>
/// GİB documents carry Turkish local dates. Turkey has kept UTC+3 all year since 2016, so a fixed
/// offset avoids depending on time zone data being installed on the host.
/// </summary>
public static class TurkeyTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(3);

    public static DateTime FromUtc(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).Add(Offset);

    /// <summary>The UTC instant a Turkish calendar date (stored at midnight UTC) and local time of day name.</summary>
    public static DateTime InstantOf(DateTime date, TimeOnly? time) =>
        DateTime.SpecifyKind(date.Date + (time?.ToTimeSpan() ?? TimeSpan.Zero) - Offset, DateTimeKind.Utc);

    public static DateTime StartOfDayUtc(DateOnly day) =>
        DateTime.SpecifyKind(day.ToDateTime(TimeOnly.MinValue) - Offset, DateTimeKind.Utc);
}
