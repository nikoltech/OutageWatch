using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

namespace OutageWatch.Notifier.Infrastructure.Messengers.Telegram;

/// <summary>TelegramFormatter marks a styled text up as Telegram HTML; the whole text is escaped, DTEK strings included.</summary>
internal static class TelegramFormatter
{
    public static string Format(StyledText text) => string.Join('\n', text.Blocks.Select(Format));

    private static string Format(TextBlock block)
    {
        var lines = string.Join('\n', block.Lines.Select(Format));

        return block.Collapsible ? $"<blockquote expandable>{lines}</blockquote>" : lines;
    }

    private static string Format(TextLine line) => string.Concat(line.Spans.Select(Format));

    private static string Format(TextSpan span)
    {
        var escaped = span.Text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");

        return span.Role switch
        {
            SpanRole.Past => $"<s>{escaped}</s>",
            SpanRole.Muted => $"<i>{escaped}</i>",
            SpanRole.Heading or SpanRole.Current => $"<b>{escaped}</b>",
            _ => escaped,
        };
    }
}
