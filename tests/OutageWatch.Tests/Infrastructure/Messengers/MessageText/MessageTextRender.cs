using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

namespace OutageWatch.Tests.Infrastructure.Messengers.MessageText;

internal static class MessageTextRender
{
    /// <summary>Plain renders lines separated by newlines, with past spans as [p:…] and current spans as [c:…].</summary>
    public static string Plain(StyledText text) => string.Join('\n', text.Lines.Select(Line));

    private static string Line(TextLine line) => string.Concat(line.Spans.Select(span => span.Role switch
    {
        SpanRole.Past => $"[p:{span.Text}]",
        SpanRole.Current => $"[c:{span.Text}]",
        _ => span.Text,
    }));
}
