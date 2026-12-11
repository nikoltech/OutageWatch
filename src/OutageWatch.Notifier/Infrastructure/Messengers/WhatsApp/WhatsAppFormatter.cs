using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

namespace OutageWatch.Notifier.Infrastructure.Messengers.WhatsApp;

/// <summary>WhatsAppFormatter marks a styled text up for forwarding to WhatsApp: past is struck through, current is bold.</summary>
internal static class WhatsAppFormatter
{
    public static string Format(StyledText text) => string.Join('\n', text.Lines.Select(Format));

    private static string Format(TextLine line) => string.Concat(line.Spans.Select(Format));

    private static string Format(TextSpan span) => span.Role switch
    {
        SpanRole.Past => $"~{span.Text}~",
        SpanRole.Current => $"*{span.Text}*",
        _ => span.Text,
    };
}
