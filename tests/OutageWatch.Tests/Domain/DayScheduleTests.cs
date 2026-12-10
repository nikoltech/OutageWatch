using OutageWatch.Core.Domain;
using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Domain;

public class DayScheduleTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(23)]
    [InlineData(25)]
    public void Constructor_NotTwentyFourHours_ThrowsArgumentException(int hourCount)
    {
        var hours = Enumerable.Repeat(HourSlot.Yes, hourCount).ToArray();

        Assert.Throws<ArgumentException>(() => new DaySchedule(FirstDay, hours));
    }

    [Fact]
    public void Constructor_TwentyFourHours_KeepsDateAndHours()
    {
        var schedule = Day(FirstDay, (3, HourSlot.No));

        Assert.Equal(FirstDay, schedule.Date);
        Assert.Equal(24, schedule.Hours.Count);
        Assert.Equal(HourSlot.No, schedule.Hours[2]);
    }
}
