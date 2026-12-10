using OutageWatch.Core.Domain;
using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Domain;

public class SnapshotDiffDaysTests
{
    [Fact]
    public void Compare_IdenticalSnapshots_ReturnsNoChanges()
    {
        var old = SnapshotOf(DayOff(FirstDay, 3), DayOff(SecondDay, 5));
        var current = SnapshotOf(DayOff(FirstDay, 3), DayOff(SecondDay, 5));

        Assert.Empty(SnapshotDiff.Compare(old, current));
    }

    [Fact]
    public void Compare_OnlyUpdatedAtDiffers_ReturnsNoChanges()
    {
        var old = SnapshotOf(DayOff(FirstDay, 3), updatedAt: UpdatedAt);
        var current = SnapshotOf(DayOff(FirstDay, 3), updatedAt: UpdatedAt.AddMinutes(5));

        Assert.Empty(SnapshotDiff.Compare(old, current));
    }

    [Fact]
    public void Compare_TomorrowPublished_ReturnsOnlyDayPublished()
    {
        var old = SnapshotOf(Day(FirstDay));
        var current = SnapshotOf(Day(FirstDay), DayOff(SecondDay, 3, 4));

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new DayPublished(SecondDay)], changes);
    }

    [Fact]
    public void Compare_TomorrowWithdrawn_ReturnsDayWithdrawn()
    {
        var old = SnapshotOf(Day(FirstDay), DayOff(SecondDay, 3));
        var current = SnapshotOf(Day(FirstDay));

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new DayWithdrawn(SecondDay)], changes);
    }

    [Fact]
    public void Compare_WithdrawnTomorrowReturns_ReturnsDayPublished()
    {
        var withdrawn = SnapshotOf(Day(FirstDay));
        var returned = SnapshotOf(Day(FirstDay), DayOff(SecondDay, 3));

        var changes = SnapshotDiff.Compare(withdrawn, returned);

        Assert.Equal([new DayPublished(SecondDay)], changes);
    }

    [Fact]
    public void Compare_MidnightRollover_ComparesOldTomorrowWithNewToday()
    {
        var old = SnapshotOf(DayOff(FirstDay, 3), DayOff(SecondDay, 5));
        var current = SnapshotOf(DayOff(SecondDay, 5));

        Assert.Empty(SnapshotDiff.Compare(old, current));
    }

    [Fact]
    public void Compare_MidnightRolloverWithEditedDay_ReportsChangeOnThatDate()
    {
        var old = SnapshotOf(DayOff(FirstDay, 3), DayOff(SecondDay, 5));
        var current = SnapshotOf(DayOff(SecondDay, 5, 6));

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new OutageChanged(SecondDay, Off(4, 5), Off(4, 6))], changes);
    }

    [Fact]
    public void Compare_TodayAfterNightPause_ReturnsOnlyDayPublished()
    {
        var old = SnapshotOf(DayOff(FirstDay, 3));
        var current = SnapshotOf(DayOff(SecondDay, 3));

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new DayPublished(SecondDay)], changes);
    }

    [Fact]
    public void Compare_OldDateLaterThanNewToday_ReturnsDayWithdrawn()
    {
        var old = SnapshotOf(Day(SecondDay));
        var current = SnapshotOf(Day(FirstDay));

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new DayPublished(FirstDay), new DayWithdrawn(SecondDay)], changes);
    }

    [Fact]
    public void Compare_DifferentQueues_ThrowsArgumentException()
    {
        var old = SnapshotOf(Day(FirstDay));
        var current = SnapshotOf(Day(FirstDay), queue: new QueueId("GPV9.8"));

        Assert.Throws<ArgumentException>(() => SnapshotDiff.Compare(old, current));
    }

    [Fact]
    public void Compare_ChangeInAlreadyPassedHours_IsStillReported()
    {
        var old = SnapshotOf(DayOff(FirstDay, 1));
        var current = SnapshotOf(Day(FirstDay));

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new OutageRemoved(FirstDay, Off(0, 1))], changes);
    }
}
