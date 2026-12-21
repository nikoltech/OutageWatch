using OutageWatch.Core.Application;
using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Messengers.MessageText;

public class MessageTextBuilderOutageTests
{
    private static readonly DateTimeOffset CheckedAt = new(2031, 3, 10, 14, 0, 0, TimeSpan.FromHours(2));

    [Fact]
    public void Build_UnscheduledOutage_IsOneBlockOfTwoLines()
    {
        var text = MessageTextBuilder.Build(new Notification.UnscheduledOutage(Schedules.Outage, CheckedAt), Zones.Kyiv);

        var block = Assert.Single(text.Blocks);
        Assert.Equal(2, block.Lines.Count);
        Assert.False(block.Collapsible);
    }

    [Fact]
    public void Build_UnscheduledOutage_ShowsNoTypeOrAddress()
    {
        var text = Render(new Notification.UnscheduledOutage(Schedules.Outage, CheckedAt));

        Assert.DoesNotContain("Type A", text);
        Assert.Contains("Reason A", text);
    }

    [Fact]
    public void Build_UnscheduledOutageEnded_SaysTheScheduleIsInForce() =>
        Assert.Equal(
            "✅ Відключення поза графіком більше не діє. Графік у силі.",
            Render(new Notification.UnscheduledOutageEnded(CheckedAt)));

    private static string Render(Notification notification) =>
        MessageTextRender.Plain(MessageTextBuilder.Build(notification, Zones.Kyiv));
}
