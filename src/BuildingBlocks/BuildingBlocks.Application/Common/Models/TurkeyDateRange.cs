namespace BuildingBlocks.Application.Common.Models;

/// <summary>
/// Lists filter by calendar days as people in Turkey see them (UTC+3 all year), while the database keeps UTC.
/// A range's both days are included.
/// </summary>
public static class TurkeyDateRange
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(3);

    /// <summary>The UTC instant the day starts in Turkey.</summary>
    public static DateTime? StartUtc(DateOnly? day) =>
        day.HasValue ? DateTime.SpecifyKind(day.Value.ToDateTime(TimeOnly.MinValue) - Offset, DateTimeKind.Utc) : null;

    /// <summary>The UTC instant the day after ends in Turkey begins; compare with &lt;.</summary>
    public static DateTime? EndUtcExclusive(DateOnly? day) => StartUtc(day?.AddDays(1));
}
