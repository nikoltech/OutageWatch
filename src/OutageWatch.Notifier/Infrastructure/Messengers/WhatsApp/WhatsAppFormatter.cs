using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

namespace OutageWatch.Notifier.Infrastructure.Messengers.WhatsApp;

/// <summary>WhatsAppFormatter marks a styled text up for forwarding to WhatsApp: strike and bold only.</summary>
internal static class WhatsAppFormatter
{
    public static string Format(StyledText text) =>
        string.Join('\n', text.Blocks.SelectMany(block => block.Lines).Select(Format));

    private static string Format(TextLine line) => string.Concat(line.Spans.Select(Format));

    private static string Format(TextSpan span) => span.Role switch
    {
        SpanRole.Past => $"~{span.Text}~",
        SpanRole.Muted => $"_{span.Text}_",
        SpanRole.Heading or SpanRole.Current => $"*{span.Text}*",
        _ => span.Text,
    };
}
