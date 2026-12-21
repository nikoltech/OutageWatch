using OutageWatch.Core.Domain;

namespace OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

/// <summary>OutageText words an address outage in two lines: when it lasts, then DTEK's reason.</summary>
internal static class OutageText
{
    private const string Prefix = "🛠 Відключення поза графіком: ";

    /// <summary>IsInProgress tells whether the outage has started; its end is not considered.</summary>
    public static bool IsInProgress(AddressOutage outage, Moment moment) => moment.IsAtOrAfter(outage.Start);

    public static StyledText Message(AddressOutage outage, Moment moment) => new([new TextBlock(Lines(outage, moment))]);

    public static IReadOnlyList<TextLine> Lines(AddressOutage outage, Moment moment)
    {
        var timing = IsInProgress(outage, moment) ? InProgressTiming(outage, moment) : UpcomingTiming(outage);
        List<TextLine> lines = [TextLine.Of($"{Prefix}{timing}", SpanRole.Heading)];

        if (!string.IsNullOrWhiteSpace(outage.Reason))
            lines.Add(TextLine.Of(Sentence(outage.Reason)));

        return lines;
    }

    private static string InProgressTiming(AddressOutage outage, Moment moment) => outage.End is { } end
        ? $"орієнтовно {Until(end, moment.Date)}."
        : "час не уточнено.";

    private static string UpcomingTiming(AddressOutage outage)
    {
        var startDay = DateOnly.FromDateTime(outage.Start);
        var from = $"з {TextFormat.Time(outage.Start)}, {TextFormat.Date(startDay)}";

        return outage.End is { } end
            ? $"{from} {Until(end, startDay)}."
            : $"{from}, час закінчення не уточнено.";
    }

    // the end's date is named only when it is not the reference day
    private static string Until(DateTime end, DateOnly referenceDay)
    {
        var until = $"до {TextFormat.Time(end)}";

        return DateOnly.FromDateTime(end) == referenceDay ? until : $"{until}, {TextFormat.Date(end)}";
    }

    private static string Sentence(string reason)
    {
        var trimmed = reason.Trim();

        return trimmed.EndsWith('.') ? trimmed : $"{trimmed}.";
    }
}
