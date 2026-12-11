using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

namespace OutageWatch.Tests.Infrastructure.Messengers.MessageText;

internal static class MessageTextRender
{
    private const string CollapsiblePrefix = "┃ ";

    /// <summary>Plain renders lines separated by newlines: headings as [h:…], past as [p:…], current as [c:…], muted as [m:…], collapsible lines after ┃.</summary>
    public static string Plain(StyledText text) => string.Join('\n', text.Blocks.SelectMany(Lines));

    private static IEnumerable<string> Lines(TextBlock block) =>
        block.Lines.Select(line => (block.Collapsible ? CollapsiblePrefix : "") + Line(line));

    private static string Line(TextLine line) => string.Concat(line.Spans.Select(span => span.Role switch
    {
        SpanRole.Heading => $"[h:{span.Text}]",
        SpanRole.Past => $"[p:{span.Text}]",
        SpanRole.Current => $"[c:{span.Text}]",
        SpanRole.Muted => $"[m:{span.Text}]",
        _ => span.Text,
    }));
}
