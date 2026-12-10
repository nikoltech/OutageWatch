using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Domain;

public class QueueScheduleTests
{
    [Fact]
    public void Constructor_TomorrowIsNextDay_KeepsTomorrow()
    {
        var tomorrow = Day(SecondDay);

        var schedule = QueueOf(Day(FirstDay), tomorrow);

        Assert.Same(tomorrow, schedule.Tomorrow);
    }

    [Fact]
    public void Constructor_TomorrowNotPublished_TomorrowIsNull()
    {
        var schedule = QueueOf(Day(FirstDay));

        Assert.Null(schedule.Tomorrow);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(2)]
    public void Constructor_TomorrowIsNotNextDay_ThrowsArgumentException(int dayOffset)
    {
        var tomorrow = Day(FirstDay.AddDays(dayOffset));

        Assert.Throws<ArgumentException>(() => QueueOf(Day(FirstDay), tomorrow));
    }
}
