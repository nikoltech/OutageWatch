using OutageWatch.Core.Domain;
using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Domain;

public class SnapshotDiffAddressTests
{
    private static readonly AddressOutage Ended = Outage with { End = new DateTime(2031, 3, 10, 14, 0, 0) };

    [Fact]
    public void Compare_AddressOutageAppears_ReturnsChangeFromNull()
    {
        var old = SnapshotOf(Day(FirstDay));
        var current = SnapshotOf(Day(FirstDay), addressOutage: Outage);

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new AddressOutageChanged(null, Outage)], changes);
    }

    [Fact]
    public void Compare_AddressOutageDisappears_ReturnsChangeToNull()
    {
        var old = SnapshotOf(Day(FirstDay), addressOutage: Outage);
        var current = SnapshotOf(Day(FirstDay));

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new AddressOutageChanged(Outage, null)], changes);
    }

    [Fact]
    public void Compare_AddressOutageGetsEndTime_ReturnsChangeWithPrevious()
    {
        var old = SnapshotOf(Day(FirstDay), addressOutage: Outage);
        var current = SnapshotOf(Day(FirstDay), addressOutage: Ended);

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new AddressOutageChanged(Outage, Ended)], changes);
    }

    [Fact]
    public void Compare_AddressOutageReasonChanges_ReturnsChange() =>
        AssertChange(Outage with { Reason = "Reason B" });

    [Fact]
    public void Compare_AddressOutageStartChanges_ReturnsChange() =>
        AssertChange(Outage with { Start = new DateTime(2031, 3, 10, 9, 0, 0) });

    [Fact]
    public void Compare_AddressOutageOnlyTypeChanges_ReturnsNoChanges()
    {
        var old = SnapshotOf(Day(FirstDay), addressOutage: Outage);
        var current = SnapshotOf(Day(FirstDay), addressOutage: Outage with { Type = "Type B" });

        Assert.Empty(SnapshotDiff.Compare(old, current));
    }

    [Fact]
    public void Compare_SameAddressOutage_ReturnsNoChanges()
    {
        var old = SnapshotOf(Day(FirstDay), addressOutage: Outage);
        var current = SnapshotOf(Day(FirstDay), addressOutage: Outage with { });

        Assert.Empty(SnapshotDiff.Compare(old, current));
    }

    [Fact]
    public void Compare_ScheduleAndAddressChange_AddressChangeComesLast()
    {
        var old = SnapshotOf(DayOff(FirstDay, 3));
        var current = SnapshotOf(DayOff(FirstDay, 4), addressOutage: Outage);

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal(
            [
                new OutageRemoved(Queue, FirstDay, Off(2, 3)),
                new OutageAdded(Queue, FirstDay, Off(3, 4)),
                new AddressOutageChanged(null, Outage),
            ],
            changes);
    }

    private static void AssertChange(AddressOutage changed)
    {
        var changes = SnapshotDiff.Compare(
            SnapshotOf(Day(FirstDay), addressOutage: Outage),
            SnapshotOf(Day(FirstDay), addressOutage: changed));

        Assert.Equal([new AddressOutageChanged(Outage, changed)], changes);
    }
}
