using System.Reflection;
using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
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
    public void Build_UnscheduledOutage_ShowsOnlyReasonAndTimes()
    {
        var outage = new AddressOutage("Type A", "Reason A", new DateTime(2031, 3, 10, 8, 0, 0), new DateTime(2031, 3, 10, 17, 0, 0));

        var text = Render(new Notification.UnscheduledOutage(outage, CheckedAt));

        Assert.Equal("[h:🛠 Відключення поза графіком: орієнтовно до 17:00.]\nReason A.", text);
        Assert.DoesNotContain("Type A", text);
    }

    [Fact]
    public void Build_UnscheduledOutageEnded_SaysTheScheduleIsInForce() =>
        Assert.Equal(
            "✅ Відключення поза графіком більше не діє. Графік у силі.",
            Render(new Notification.UnscheduledOutageEnded(CheckedAt)));

    [Fact]
    public void AddressOutage_Members_HaveNoAddressFields() =>
        Assert.Equal(
            ["Type", "Reason", "Start", "End"],
            typeof(AddressOutage).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.Name != "EqualityContract")
                .Select(property => property.Name));

    private static string Render(Notification notification) =>
        MessageTextRender.Plain(MessageTextBuilder.Build(notification, Zones.Kyiv));
}
