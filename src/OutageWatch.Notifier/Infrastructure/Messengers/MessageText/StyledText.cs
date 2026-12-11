namespace OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

/// <summary>SpanRole says what a span means; how a heading, the past or the current is shown is up to the channel.</summary>
internal enum SpanRole
{
    Normal,
    Heading,
    Past,
    Current,
    Muted,
}

internal sealed record TextSpan(string Text, SpanRole Role);

/// <summary>TextLine is a line of spans; a line without spans is an empty line.</summary>
internal sealed record TextLine(IReadOnlyList<TextSpan> Spans)
{
    public static readonly TextLine Blank = new([]);

    public static TextLine Of(string text, SpanRole role = SpanRole.Normal) => new([new TextSpan(text, role)]);
}

/// <summary>TextBlock is lines shown together; a collapsible block may be folded by a channel that can.</summary>
internal sealed record TextBlock(IReadOnlyList<TextLine> Lines, bool Collapsible = false);

/// <summary>StyledText is a message as blocks of lines of spans, without any channel's markup or escaping.</summary>
internal sealed record StyledText(IReadOnlyList<TextBlock> Blocks)
{
    public static StyledText Single(string text) => new([new TextBlock([TextLine.Of(text)])]);
}
