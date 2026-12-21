using OutageWatch.Core.Application;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Application;

public class NotificationTests
{
    private static readonly DateTimeOffset Since = new(2031, 3, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset CheckedAt = Since.AddMinutes(30);

    [Fact]
    public void CheckedAt_ReadThroughBase_ReturnsGivenMoment()
    {
        Notification notification = new Notification.SourceRecovered(Since, CheckedAt);

        Assert.Equal(CheckedAt, notification.CheckedAt);
    }

    [Fact]
    public void Equals_SameValues_AreEqual() =>
        Assert.Equal(new Notification.SourceRecovered(Since, CheckedAt), new Notification.SourceRecovered(Since, CheckedAt));

    [Fact]
    public void CheckedAt_UnscheduledOutageReadThroughBase_ReturnsGivenMoment()
    {
        Notification outage = new Notification.UnscheduledOutage(Schedules.Outage, CheckedAt);
        Notification ended = new Notification.UnscheduledOutageEnded(CheckedAt);

        Assert.Equal([CheckedAt, CheckedAt], [outage.CheckedAt, ended.CheckedAt]);
    }
}
