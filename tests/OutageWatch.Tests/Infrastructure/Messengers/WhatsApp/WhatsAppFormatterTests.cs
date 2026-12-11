using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Notifier.Infrastructure.Messengers.WhatsApp;

namespace OutageWatch.Tests.Infrastructure.Messengers.WhatsApp;

public class WhatsAppFormatterTests
{
    [Fact]
    public void Format_Roles_MarksPastStruckAndCurrentBold()
    {
        var text = new StyledText([
            TextLine.Of("past", SpanRole.Past),
            TextLine.Of("current", SpanRole.Current),
            TextLine.Of("normal"),
        ]);

        Assert.Equal("~past~\n*current*\nnormal", WhatsAppFormatter.Format(text));
    }

    [Fact]
    public void Format_BlankLineAndSeveralSpans_KeepsLayout()
    {
        var text = new StyledText([
            new TextLine([new TextSpan("a", SpanRole.Current), new TextSpan(" · b", SpanRole.Normal)]),
            TextLine.Blank,
            TextLine.Of("c"),
        ]);

        Assert.Equal("*a* · b\n\nc", WhatsAppFormatter.Format(text));
    }

    [Fact]
    public void Format_MarkupCharactersInText_AreLeftAsIs()
    {
        var text = new StyledText([TextLine.Of("a < b & c")]);

        Assert.Equal("a < b & c", WhatsAppFormatter.Format(text));
    }
}
