using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Domain;

public class SnapshotTests
{
    [Fact]
    public void Constructor_QueuesInDtekOrder_KeepsOrder()
    {
        var first = QueueOf(Day(FirstDay), queue: OtherQueue);
        var second = QueueOf(Day(FirstDay));

        var snapshot = SnapshotOf([first, second]);

        Assert.Equal([first, second], snapshot.Queues);
    }

    [Fact]
    public void Constructor_NoQueues_ThrowsArgumentException() =>
        Assert.Throws<ArgumentException>(() => SnapshotOf([]));

    [Fact]
    public void Constructor_RepeatedQueue_ThrowsArgumentException() =>
        Assert.Throws<ArgumentException>(() => SnapshotOf([QueueOf(Day(FirstDay)), QueueOf(Day(FirstDay))]));

    [Fact]
    public void Constructor_QueuesDifferInToday_ThrowsArgumentException() =>
        Assert.Throws<ArgumentException>(() =>
            SnapshotOf([QueueOf(Day(FirstDay)), QueueOf(Day(SecondDay), queue: OtherQueue)]));

    [Fact]
    public void Constructor_OnlyOneQueueHasTomorrow_ThrowsArgumentException() =>
        Assert.Throws<ArgumentException>(() =>
            SnapshotOf([QueueOf(Day(FirstDay), Day(SecondDay)), QueueOf(Day(FirstDay), queue: OtherQueue)]));
}
