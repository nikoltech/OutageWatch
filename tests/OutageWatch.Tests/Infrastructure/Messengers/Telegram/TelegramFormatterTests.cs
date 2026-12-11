using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Notifier.Infrastructure.Messengers.Telegram;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Messengers.Telegram;

public class TelegramFormatterTests
{
    [Fact]
    public void Format_Roles_MarksHeadingAndCurrentBoldAndPastStruck()
    {
        var text = Plain(
            TextLine.Of("heading", SpanRole.Heading),
            TextLine.Of("past", SpanRole.Past),
            TextLine.Of("current", SpanRole.Current),
            TextLine.Of("muted", SpanRole.Muted),
            TextLine.Of("normal"));

        Assert.Equal("<b>heading</b>\n<s>past</s>\n<b>current</b>\n<i>muted</i>\nnormal", TelegramFormatter.Format(text));
    }

    [Fact]
    public void Format_LineOfSeveralSpans_JoinsThemWithoutSeparator()
    {
        var text = Plain(new TextLine([new TextSpan("a", SpanRole.Current), new TextSpan(" · b", SpanRole.Normal)]));

        Assert.Equal("<b>a</b> · b", TelegramFormatter.Format(text));
    }

    [Fact]
    public void Format_BlankLine_KeepsAnEmptyLine() =>
        Assert.Equal("a\n\nb", TelegramFormatter.Format(Plain(TextLine.Of("a"), TextLine.Blank, TextLine.Of("b"))));

    [Fact]
    public void Format_CollapsibleBlock_BecomesAnExpandableQuote()
    {
        var text = new StyledText([
            new TextBlock([TextLine.Of("a")]),
            new TextBlock([TextLine.Of("title", SpanRole.Heading), TextLine.Of("b")], Collapsible: true),
            new TextBlock([TextLine.Of("c")]),
        ]);

        Assert.Equal("a\n<blockquote expandable><b>title</b>\nb</blockquote>\nc", TelegramFormatter.Format(text));
    }

    [Theory]
    [InlineData("a < b", "a &lt; b")]
    [InlineData("a > b", "a &gt; b")]
    [InlineData("a & b", "a &amp; b")]
    [InlineData("&lt;", "&amp;lt;")]
    public void Format_MarkupCharactersInText_AreEscaped(string source, string expected) =>
        Assert.Equal(expected, TelegramFormatter.Format(Plain(TextLine.Of(source))));

    [Fact]
    public void Format_MarkupCharactersInMarkedSpan_AreEscapedInsideTheTags() =>
        Assert.Equal("<s>&lt;i&gt;</s>", TelegramFormatter.Format(Plain(TextLine.Of("<i>", SpanRole.Past))));

    [Fact]
    public void Format_MarkupCharactersInsideCollapsibleBlock_AreEscaped()
    {
        var text = new StyledText([new TextBlock([TextLine.Of("<b>")], Collapsible: true)]);

        Assert.Equal("<blockquote expandable>&lt;b&gt;</blockquote>", TelegramFormatter.Format(text));
    }

    [Fact]
    public void Format_AddressOutageWithMarkupFromDtek_IsEscaped()
    {
        var outage = new AddressOutage("Type", "<b>Reason</b> & co", new DateTime(2031, 3, 10, 8, 0, 0), null);
        var day = Schedules.Day(Schedules.FirstDay);
        var notification = new Notification.CurrentSchedule(
            Schedules.SnapshotOf(day, addressOutage: outage),
            new DateTimeOffset(2031, 3, 10, 12, 0, 0, TimeSpan.FromHours(2)));

        var html = TelegramFormatter.Format(MessageTextBuilder.Build(notification, Zones.Kyiv));

        Assert.Contains("&lt;b&gt;Reason&lt;/b&gt; &amp; co", html);
        Assert.DoesNotContain("<b>Reason", html);
    }

    private static StyledText Plain(params TextLine[] lines) => new([new TextBlock(lines)]);
}
