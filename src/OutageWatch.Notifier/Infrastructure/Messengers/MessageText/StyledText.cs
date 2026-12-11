namespace OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

/// <summary>SpanRole says what a span means; how the past or the current is shown is up to the channel.</summary>
internal enum SpanRole
{
    Normal,
    Past,
    Current,
}

internal sealed record TextSpan(string Text, SpanRole Role);

internal sealed record TextLine(IReadOnlyList<TextSpan> Spans)
{
    public static readonly TextLine Blank = new([]);

    public static TextLine Of(string text, SpanRole role = SpanRole.Normal) => new([new TextSpan(text, role)]);
}

/// <summary>StyledText is a message as lines of spans, without any channel's markup or escaping.</summary>
internal sealed record StyledText(IReadOnlyList<TextLine> Lines);
