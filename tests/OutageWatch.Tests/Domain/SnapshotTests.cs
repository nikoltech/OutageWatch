using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Domain;

public class SnapshotTests
{
    [Fact]
    public void Constructor_TomorrowIsNextDay_KeepsTomorrow()
    {
        var tomorrow = Day(SecondDay);

        var snapshot = SnapshotOf(Day(FirstDay), tomorrow);

        Assert.Same(tomorrow, snapshot.Tomorrow);
    }

    [Fact]
    public void Constructor_TomorrowNotPublished_TomorrowIsNull()
    {
        var snapshot = SnapshotOf(Day(FirstDay));

        Assert.Null(snapshot.Tomorrow);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(2)]
    public void Constructor_TomorrowIsNotNextDay_ThrowsArgumentException(int dayOffset)
    {
        var tomorrow = Day(FirstDay.AddDays(dayOffset));

        Assert.Throws<ArgumentException>(() => SnapshotOf(Day(FirstDay), tomorrow));
    }
}
