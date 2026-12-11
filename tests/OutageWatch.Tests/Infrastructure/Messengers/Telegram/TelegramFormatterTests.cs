using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Notifier.Infrastructure.Messengers.Telegram;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Messengers.Telegram;

public class TelegramFormatterTests
{
    [Fact]
    public void Format_Roles_MarksPastStruckAndCurrentBold()
    {
        var text = new StyledText([
            TextLine.Of("past", SpanRole.Past),
            TextLine.Of("current", SpanRole.Current),
            TextLine.Of("normal"),
        ]);

        Assert.Equal("<s>past</s>\n<b>current</b>\nnormal", TelegramFormatter.Format(text));
    }

    [Fact]
    public void Format_LineOfSeveralSpans_JoinsThemWithoutSeparator()
    {
        var text = new StyledText([new TextLine([new TextSpan("a", SpanRole.Current), new TextSpan(" · b", SpanRole.Normal)])]);

        Assert.Equal("<b>a</b> · b", TelegramFormatter.Format(text));
    }

    [Fact]
    public void Format_BlankLine_KeepsAnEmptyLine()
    {
        var text = new StyledText([TextLine.Of("a"), TextLine.Blank, TextLine.Of("b")]);

        Assert.Equal("a\n\nb", TelegramFormatter.Format(text));
    }

    [Theory]
    [InlineData("a < b", "a &lt; b")]
    [InlineData("a > b", "a &gt; b")]
    [InlineData("a & b", "a &amp; b")]
    [InlineData("&lt;", "&amp;lt;")]
    public void Format_MarkupCharactersInText_AreEscaped(string source, string expected)
    {
        var text = new StyledText([TextLine.Of(source)]);

        Assert.Equal(expected, TelegramFormatter.Format(text));
    }

    [Fact]
    public void Format_MarkupCharactersInMarkedSpan_AreEscapedInsideTheTags()
    {
        var text = new StyledText([TextLine.Of("<i>", SpanRole.Past)]);

        Assert.Equal("<s>&lt;i&gt;</s>", TelegramFormatter.Format(text));
    }

    [Fact]
    public void Format_AddressOutageWithMarkupFromDtek_IsEscaped()
    {
        var outage = new AddressOutage("<b>Type</b> & co", "Reason", new DateTime(2031, 3, 10, 8, 0, 0), null);
        var day = Schedules.Day(Schedules.FirstDay);
        var notification = new Notification.CurrentSchedule(Schedules.SnapshotOf(day, addressOutage: outage), new DateTimeOffset(2031, 3, 10, 12, 0, 0, TimeSpan.FromHours(2)));

        var html = TelegramFormatter.Format(MessageTextBuilder.Build(notification, Zones.Kyiv));

        Assert.Contains("&lt;b&gt;Type&lt;/b&gt; &amp; co", html);
        Assert.DoesNotContain("<b>Type", html);
    }
}
