using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Messengers.MessageText;

public class OutageTextTests
{
    private static readonly Moment Now = Moment.Of(new DateTimeOffset(2031, 3, 10, 14, 0, 0, TimeSpan.FromHours(2)), Zones.Kyiv);
    private static readonly DateTime Earlier = new(2031, 3, 10, 8, 0, 0);
    private static readonly DateTime Later = new(2031, 3, 12, 9, 0, 0);

    [Fact]
    public void Lines_InProgressEndsToday_SaysUntilTime() =>
        Assert.Equal(
            "[h:🛠 Відключення поза графіком: орієнтовно до 17:00.]\nReason A.",
            Render(Earlier, new DateTime(2031, 3, 10, 17, 0, 0)));

    [Fact]
    public void Lines_InProgressEndsAnotherDay_AddsTheDate() =>
        Assert.Equal(
            "[h:🛠 Відключення поза графіком: орієнтовно до 17:00, 11 березня.]\nReason A.",
            Render(Earlier, new DateTime(2031, 3, 11, 17, 0, 0)));

    [Fact]
    public void Lines_InProgressWithoutEnd_SaysTimeUnknown() =>
        Assert.Equal("[h:🛠 Відключення поза графіком: час не уточнено.]\nReason A.", Render(Earlier, end: null));

    [Fact]
    public void Lines_NotStartedYetWithEnd_SaysFromAndUntil() =>
        Assert.Equal(
            "[h:🛠 Відключення поза графіком: з 09:00, 12 березня до 17:00.]\nReason A.",
            Render(Later, new DateTime(2031, 3, 12, 17, 0, 0)));

    [Fact]
    public void Lines_NotStartedYetEndsAnotherDay_AddsTheDateToTheEnd() =>
        Assert.Equal(
            "[h:🛠 Відключення поза графіком: з 09:00, 12 березня до 17:00, 13 березня.]\nReason A.",
            Render(Later, new DateTime(2031, 3, 13, 17, 0, 0)));

    [Fact]
    public void Lines_NotStartedYetWithoutEnd_SaysEndUnknown() =>
        Assert.Equal(
            "[h:🛠 Відключення поза графіком: з 09:00, 12 березня, час закінчення не уточнено.]\nReason A.",
            Render(Later, end: null));

    [Fact]
    public void Lines_ReasonEndsWithDot_AddsNoSecondDot() =>
        Assert.EndsWith("\nАварійні роботи.", Render(Earlier, end: null, reason: "Аварійні роботи."));

    [Fact]
    public void Lines_EmptyReason_HasOnlyTheFirstLine() =>
        Assert.Equal("[h:🛠 Відключення поза графіком: час не уточнено.]", Render(Earlier, end: null, reason: " "));

    private static string Render(DateTime start, DateTime? end = null, string reason = "Reason A")
    {
        var outage = new AddressOutage("Type A", reason, start, end);

        return MessageTextRender.Plain(new StyledText([new TextBlock(OutageText.Lines(outage, Now))]));
    }
}
