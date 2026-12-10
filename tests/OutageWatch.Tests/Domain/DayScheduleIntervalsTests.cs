using OutageWatch.Core.Domain;
using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Domain;

public class DayScheduleIntervalsTests
{
    [Fact]
    public void Intervals_AllHoursOn_SingleOnInterval()
    {
        var schedule = Day(FirstDay);

        Assert.Equal([On(0, 24)], schedule.Intervals);
    }

    [Fact]
    public void Intervals_AllHoursOff_SingleOffInterval()
    {
        var schedule = DayOff(FirstDay, Enumerable.Range(1, 24).ToArray());

        Assert.Equal([Off(0, 24)], schedule.Intervals);
    }

    [Fact]
    public void Intervals_AdjacentHoursWithSameState_AreMerged()
    {
        var schedule = DayOff(FirstDay, 3, 4, 5);

        Assert.Equal([On(0, 2), Off(2, 5), On(5, 24)], schedule.Intervals);
    }

    [Fact]
    public void Intervals_SeparatedOffHours_StayApart()
    {
        var schedule = DayOff(FirstDay, 3, 5);

        Assert.Equal([On(0, 2), Off(2, 3), On(3, 4), Off(4, 5), On(5, 24)], schedule.Intervals);
    }

    [Fact]
    public void Intervals_FirstHalf_SplitsHourAtThirtyMinutes()
    {
        var schedule = Day(FirstDay, (3, HourSlot.First));

        Assert.Equal([On(0, 2), Off(2, 2.5), On(2.5, 24)], schedule.Intervals);
    }

    [Fact]
    public void Intervals_SecondHalf_SplitsHourAtThirtyMinutes()
    {
        var schedule = Day(FirstDay, (3, HourSlot.Second));

        Assert.Equal([On(0, 2.5), Off(2.5, 3), On(3, 24)], schedule.Intervals);
    }

    [Fact]
    public void Intervals_SecondHalfThenFirstHalf_MergeAcrossHourBoundary()
    {
        var schedule = Day(FirstDay, (3, HourSlot.Second), (4, HourSlot.First));

        Assert.Equal([On(0, 2.5), Off(2.5, 3.5), On(3.5, 24)], schedule.Intervals);
    }

    [Fact]
    public void Intervals_FirstHalfThenSecondHalf_LeaveOnBetween()
    {
        var schedule = Day(FirstDay, (3, HourSlot.First), (4, HourSlot.Second));

        Assert.Equal([On(0, 2), Off(2, 2.5), On(2.5, 3.5), Off(3.5, 4), On(4, 24)], schedule.Intervals);
    }

    [Fact]
    public void Intervals_FullHourThenFirstHalf_MergeIntoOneOffInterval()
    {
        var schedule = Day(FirstDay, (3, HourSlot.No), (4, HourSlot.First));

        Assert.Equal([On(0, 2), Off(2, 3.5), On(3.5, 24)], schedule.Intervals);
    }

    [Fact]
    public void Intervals_FirstAndLastHourOff_TouchTheDayEdges()
    {
        var schedule = DayOff(FirstDay, 1, 24);

        Assert.Equal([Off(0, 1), On(1, 23), Off(23, 24)], schedule.Intervals);
    }

    [Fact]
    public void Intervals_MixedDay_CoverTheDayWithoutGapsAndAlternateStates()
    {
        var schedule = Day(
            FirstDay,
            (2, HourSlot.Second),
            (3, HourSlot.No),
            (7, HourSlot.First),
            (8, HourSlot.Second),
            (20, HourSlot.No),
            (21, HourSlot.No));

        var intervals = schedule.Intervals;

        Assert.Equal(TimeSpan.Zero, intervals[0].Start);
        Assert.Equal(TimeSpan.FromHours(24), intervals[^1].End);
        Assert.All(intervals.Zip(intervals.Skip(1)), pair => Assert.Equal(pair.First.End, pair.Second.Start));
        Assert.All(intervals.Zip(intervals.Skip(1)), pair => Assert.NotEqual(pair.First.State, pair.Second.State));
    }

    [Fact]
    public void Intervals_ConsecutiveDaysWithOffAtMidnight_AreNotMergedAcrossDays()
    {
        var today = DayOff(FirstDay, 24);
        var tomorrow = DayOff(SecondDay, 1);

        Assert.Equal(Off(23, 24), today.Intervals[^1]);
        Assert.Equal(Off(0, 1), tomorrow.Intervals[0]);
    }

    [Fact]
    public void Intervals_DaylightSavingTransitionDate_DurationsFollowTheWallClock()
    {
        var transitionDay = new DateOnly(2031, 3, 30);
        var schedule = DayOff(transitionDay, 3, 4);

        var total = TimeSpan.FromTicks(schedule.Intervals.Sum(interval => interval.Duration.Ticks));

        Assert.Equal(TimeSpan.FromHours(24), total);
        Assert.Equal(TimeSpan.FromHours(2), schedule.Intervals[1].Duration);
    }
}
