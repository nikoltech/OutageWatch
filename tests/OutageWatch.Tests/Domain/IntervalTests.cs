using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Domain;

public class IntervalTests
{
    [Fact]
    public void Duration_FiveHalfHours_IsTwoHoursThirtyMinutes()
    {
        var interval = Off(2, 4.5);

        Assert.Equal(TimeSpan.FromMinutes(150), interval.Duration);
    }

    [Fact]
    public void Duration_EndsAtMidnight_UsesTwentyFourHoursAsEnd()
    {
        var interval = Off(23, 24);

        Assert.Equal(TimeSpan.FromHours(1), interval.Duration);
    }
}
