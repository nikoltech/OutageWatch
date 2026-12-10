using OutageWatch.Core.Domain;
using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Domain;

public class DayScheduleIntervalAtTests
{
    private static readonly DaySchedule Schedule = DayOff(FirstDay, 3, 4);

    [Fact]
    public void IntervalAt_MomentInsideInterval_ReturnsThatInterval()
    {
        var interval = Schedule.IntervalAt(TimeSpan.FromHours(3));

        Assert.Equal(Off(2, 4), interval);
    }

    [Fact]
    public void IntervalAt_MomentOnBoundary_ReturnsIntervalStartingThere()
    {
        Assert.Equal(Off(2, 4), Schedule.IntervalAt(TimeSpan.FromHours(2)));
        Assert.Equal(On(4, 24), Schedule.IntervalAt(TimeSpan.FromHours(4)));
    }

    [Fact]
    public void IntervalAt_StartOfDay_ReturnsFirstInterval()
    {
        var interval = Schedule.IntervalAt(TimeSpan.Zero);

        Assert.Equal(On(0, 2), interval);
    }

    [Fact]
    public void IntervalAt_LastTickOfDay_ReturnsLastIntervalEndingAtMidnight()
    {
        var interval = Schedule.IntervalAt(TimeSpan.FromHours(24) - TimeSpan.FromTicks(1));

        Assert.Equal(On(4, 24), interval);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-0.5)]
    [InlineData(24)]
    [InlineData(25)]
    public void IntervalAt_OutsideDay_ThrowsArgumentOutOfRangeException(double hours)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Schedule.IntervalAt(TimeSpan.FromHours(hours)));
    }
}
