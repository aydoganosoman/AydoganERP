using Finance.Domain.Entities;

namespace AydoganERP.Tests;

public class TurkeyTimeTests
{
    [Fact]
    public void InstantOf_TakesTheLocalTimeOfDay_OffTheTurkishCalendarDate()
    {
        // 19 Dec 02:10 in Turkey is still 18 Dec 23:10 UTC.
        var instant = TurkeyTime.InstantOf(new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc), new TimeOnly(2, 10));

        Assert.Equal(new DateTime(2026, 12, 18, 23, 10, 0, DateTimeKind.Utc), instant);
        Assert.Equal(DateTimeKind.Utc, instant.Kind);
        Assert.Equal(new DateTime(2026, 12, 19, 2, 10, 0), TurkeyTime.FromUtc(instant));
    }

    [Fact]
    public void InstantOf_WithoutATime_IsTurkishMidnight()
    {
        var instant = TurkeyTime.InstantOf(new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc), null);

        Assert.Equal(new DateTime(2026, 12, 18, 21, 0, 0, DateTimeKind.Utc), instant);
    }
}
