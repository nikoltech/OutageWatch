using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Notifier.Infrastructure.Messengers.WhatsApp;

namespace OutageWatch.Tests.Infrastructure.Messengers.WhatsApp;

public class WhatsAppFormatterTests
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

        Assert.Equal("*heading*\n~past~\n*current*\n_muted_\nnormal", WhatsAppFormatter.Format(text));
    }

    [Fact]
    public void Format_BlankLineAndSeveralSpans_KeepsLayout()
    {
        var text = Plain(
            new TextLine([new TextSpan("a", SpanRole.Current), new TextSpan(" · b", SpanRole.Normal)]),
            TextLine.Blank,
            TextLine.Of("c"));

        Assert.Equal("*a* · b\n\nc", WhatsAppFormatter.Format(text));
    }

    [Fact]
    public void Format_CollapsibleBlock_IsPlainLines()
    {
        var text = new StyledText([
            new TextBlock([TextLine.Of("a")]),
            new TextBlock([TextLine.Of("title", SpanRole.Heading), TextLine.Of("b")], Collapsible: true),
            new TextBlock([TextLine.Of("c")]),
        ]);

        Assert.Equal("a\n*title*\nb\nc", WhatsAppFormatter.Format(text));
    }

    [Fact]
    public void Format_MarkupCharactersInText_AreLeftAsIs() =>
        Assert.Equal("a < b & c", WhatsAppFormatter.Format(Plain(TextLine.Of("a < b & c"))));

    private static StyledText Plain(params TextLine[] lines) => new([new TextBlock(lines)]);
}
