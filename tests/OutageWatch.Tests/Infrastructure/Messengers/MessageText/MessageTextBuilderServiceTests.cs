using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Messengers.MessageText;

public class MessageTextBuilderServiceTests
{
    private static readonly DateTimeOffset Since = new(2031, 3, 10, 12, 5, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset CheckedAt = Since.AddMinutes(30);

    [Fact]
    public void Build_QueuesChanged_ShowsBeforeAndAfter()
    {
        var notification = new Notification.QueuesChanged(
            [new QueueId("GPV3.1")],
            [new QueueId("GPV3.1"), new QueueId("GPV4.2")],
            CheckedAt);

        var text = Build(notification);

        Assert.Equal("🔀 Змінилися підчерги будинку: було 3.1 → стало 3.1, 4.2", text);
    }

    [Fact]
    public void Build_SourceUnavailable_SaysSinceWhenInTheZone()
    {
        var failure = new SourceResult.Unavailable("browser_failed");

        var text = Build(new Notification.SourceUnavailable(failure, Since, CheckedAt));

        Assert.Equal("⚠️ Графік тимчасово недоступний з 14:05. Напишемо, щойно він з'явиться.", text);
    }

    [Fact]
    public void Build_SourceUnavailable_DoesNotShowTheFailureCode()
    {
        var failure = new SourceResult.Failed("some_code");

        var text = Build(new Notification.SourceUnavailable(failure, Since, CheckedAt));

        Assert.DoesNotContain("some_code", text);
    }

    [Fact]
    public void Build_SourceRecovered_SaysItIsAvailableAgain() =>
        Assert.Equal("✅ Графік знову доступний", Build(new Notification.SourceRecovered(Since, CheckedAt)));

    [Fact]
    public void Build_UnknownNotification_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Build(new UnknownNotification(CheckedAt)));

    [Fact]
    public void Build_UnknownNotification_MessageNamesOnlyTheKind()
    {
        var notification = new UnknownNotification(CheckedAt);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Build(notification));

        Assert.Contains(nameof(UnknownNotification), exception.Message);
        Assert.DoesNotContain(notification.ToString(), exception.Message);
    }

    private static string Build(Notification notification) => MessageTextRender.Plain(MessageTextBuilder.Build(notification, Zones.Kyiv));

    private sealed record UnknownNotification(DateTimeOffset CheckedAt) : Notification(CheckedAt);
}
