using OutageWatch.Core.Domain;
using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Domain;

public class SnapshotDiffQueuesTests
{
    [Fact]
    public void Compare_QueueAdded_ReturnsOnlyQueueAdded()
    {
        var old = SnapshotOf([QueueOf(Day(FirstDay))]);
        var current = SnapshotOf([QueueOf(Day(FirstDay)), QueueOf(DayOff(FirstDay, 3), queue: OtherQueue)]);

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new QueueAdded(OtherQueue)], changes);
    }

    [Fact]
    public void Compare_QueueRemoved_ReturnsOnlyQueueRemoved()
    {
        var old = SnapshotOf([QueueOf(Day(FirstDay)), QueueOf(DayOff(FirstDay, 3), queue: OtherQueue)]);
        var current = SnapshotOf([QueueOf(Day(FirstDay))]);

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new QueueRemoved(OtherQueue)], changes);
    }

    [Fact]
    public void Compare_QueueReplaced_ReturnsRemovedThenAdded()
    {
        var old = SnapshotOf([QueueOf(Day(FirstDay))]);
        var current = SnapshotOf([QueueOf(Day(FirstDay), queue: OtherQueue)]);

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new QueueRemoved(Queue), new QueueAdded(OtherQueue)], changes);
    }

    [Fact]
    public void Compare_SharedQueueChanges_ChangeCarriesItsQueue()
    {
        var old = SnapshotOf([QueueOf(Day(FirstDay)), QueueOf(Day(FirstDay), queue: OtherQueue)]);
        var current = SnapshotOf([QueueOf(Day(FirstDay)), QueueOf(DayOff(FirstDay, 3), queue: OtherQueue)]);

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal([new OutageAdded(OtherQueue, FirstDay, Off(2, 3))], changes);
    }

    [Fact]
    public void Compare_MixedChanges_ReturnsRemovedAddedSharedAddressInOrder()
    {
        var old = SnapshotOf(
            [
                QueueOf(Day(FirstDay), queue: OtherQueue),
                QueueOf(Day(FirstDay)),
                QueueOf(Day(FirstDay), queue: ThirdQueue),
            ]);
        var current = SnapshotOf(
            [
                QueueOf(DayOff(FirstDay, 3), queue: ThirdQueue),
                QueueOf(DayOff(FirstDay, 5)),
                QueueOf(Day(FirstDay), queue: new QueueId("GPV9.6")),
            ],
            Outage);

        var changes = SnapshotDiff.Compare(old, current);

        Assert.Equal(
            [
                new QueueRemoved(OtherQueue),
                new QueueAdded(new QueueId("GPV9.6")),
                new OutageAdded(ThirdQueue, FirstDay, Off(2, 3)),
                new OutageAdded(Queue, FirstDay, Off(4, 5)),
                new AddressOutageChanged(null, Outage),
            ],
            changes);
    }
}
