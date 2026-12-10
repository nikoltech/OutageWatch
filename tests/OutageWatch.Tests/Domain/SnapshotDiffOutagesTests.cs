using OutageWatch.Core.Domain;
using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Domain;

public class SnapshotDiffOutagesTests
{
    [Fact]
    public void Compare_NewOffIntervalWithoutOverlap_ReturnsOutageAdded()
    {
        var changes = CompareToday(DayOff(FirstDay, 3), DayOff(FirstDay, 3, 6));

        Assert.Equal([new OutageAdded(Queue, FirstDay, Off(5, 6))], changes);
    }

    [Fact]
    public void Compare_OldOffIntervalWithoutOverlap_ReturnsOutageRemoved()
    {
        var changes = CompareToday(DayOff(FirstDay, 3, 6), DayOff(FirstDay, 3));

        Assert.Equal([new OutageRemoved(Queue, FirstDay, Off(5, 6))], changes);
    }

    [Fact]
    public void Compare_SameOffInterval_ReturnsNoChanges()
    {
        var changes = CompareToday(DayOff(FirstDay, 3, 4), DayOff(FirstDay, 3, 4));

        Assert.Empty(changes);
    }

    [Fact]
    public void Compare_OffIntervalExtended_ReturnsOutageChangedWithPrevious()
    {
        var changes = CompareToday(DayOff(FirstDay, 3, 4), DayOff(FirstDay, 3, 4, 5));

        Assert.Equal([new OutageChanged(Queue, FirstDay, Off(2, 4), Off(2, 5))], changes);
    }

    [Fact]
    public void Compare_OffIntervalShortened_ReturnsOutageChanged()
    {
        var changes = CompareToday(DayOff(FirstDay, 3, 4, 5), DayOff(FirstDay, 3));

        Assert.Equal([new OutageChanged(Queue, FirstDay, Off(2, 5), Off(2, 3))], changes);
    }

    [Fact]
    public void Compare_OffIntervalShifted_ReturnsOutageChanged()
    {
        var changes = CompareToday(DayOff(FirstDay, 3, 4), DayOff(FirstDay, 4, 5));

        Assert.Equal([new OutageChanged(Queue, FirstDay, Off(2, 4), Off(3, 5))], changes);
    }

    [Fact]
    public void Compare_OffIntervalTouchingOldOne_ReturnsRemovedAndAdded()
    {
        var changes = CompareToday(DayOff(FirstDay, 3), DayOff(FirstDay, 4));

        Assert.Equal([new OutageRemoved(Queue, FirstDay, Off(2, 3)), new OutageAdded(Queue, FirstDay, Off(3, 4))], changes);
    }

    [Fact]
    public void Compare_HalfHourMovedToOtherHalf_ReturnsRemovedAndAdded()
    {
        var changes = CompareToday(Day(FirstDay, (3, HourSlot.First)), Day(FirstDay, (3, HourSlot.Second)));

        Assert.Equal([new OutageRemoved(Queue, FirstDay, Off(2, 2.5)), new OutageAdded(Queue, FirstDay, Off(2.5, 3))], changes);
    }

    [Fact]
    public void Compare_OldIntervalSplit_EveryNewIntervalCarriesTheSamePrevious()
    {
        var changes = CompareToday(DayOff(FirstDay, 3, 4, 5, 6), DayOff(FirstDay, 3, 6));

        Assert.Equal(
            [
                new OutageChanged(Queue, FirstDay, Off(2, 6), Off(2, 3)),
                new OutageChanged(Queue, FirstDay, Off(2, 6), Off(5, 6)),
            ],
            changes);
    }

    [Fact]
    public void Compare_OldIntervalsMerged_ReturnsOneChangeSpanningAllPrevious()
    {
        var changes = CompareToday(DayOff(FirstDay, 3, 5), DayOff(FirstDay, 2, 3, 4, 5));

        Assert.Equal([new OutageChanged(Queue, FirstDay, Off(2, 5), Off(1, 5))], changes);
    }

    [Fact]
    public void Compare_OutageOnBothSidesOfMidnight_ComparesDaysSeparately()
    {
        var old = SnapshotOf(DayOff(FirstDay, 24), DayOff(SecondDay, 1));
        var current = SnapshotOf(DayOff(FirstDay, 24), DayOff(SecondDay, 1, 2));

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new OutageChanged(Queue, SecondDay, Off(0, 1), Off(0, 2))], changes);
    }

    [Fact]
    public void Compare_ChangesOnSeveralDays_AreOrderedByDateThenStart()
    {
        var old = SnapshotOf(DayOff(FirstDay, 10), DayOff(SecondDay, 3));
        var current = SnapshotOf(DayOff(FirstDay, 2, 20), DayOff(SecondDay, 3, 4));

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal(
            [
                new OutageAdded(Queue, FirstDay, Off(1, 2)),
                new OutageRemoved(Queue, FirstDay, Off(9, 10)),
                new OutageAdded(Queue, FirstDay, Off(19, 20)),
                new OutageChanged(Queue, SecondDay, Off(2, 3), Off(2, 4)),
            ],
            changes);
    }

    private static IReadOnlyList<ScheduleChange> CompareToday(DaySchedule old, DaySchedule current) =>
        SnapshotDiff.Compare(SnapshotOf(old), SnapshotOf(current));
}
