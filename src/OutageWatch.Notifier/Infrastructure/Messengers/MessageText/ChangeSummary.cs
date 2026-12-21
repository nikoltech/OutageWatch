using OutageWatch.Core.Domain;

namespace OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

/// <summary>ChangeSummary words every change as one line of the "what changed" list.</summary>
internal static class ChangeSummary
{
    public static IReadOnlyList<string> Lines(
        IReadOnlyList<QueueSchedule> shown,
        IReadOnlyList<ScheduleChange> changes,
        Moment moment)
    {
        var shownQueues = shown.ToDictionary(queue => queue.Queue);
        var withQueuePrefix = shown.Count > 1;
        List<string> lines = [];
        List<QueueId> hidden = [];

        foreach (var change in changes)
        {
            var queue = (change as QueueScheduleChange)?.Queue;

            if (queue is not null && !shownQueues.ContainsKey(queue))
            {
                if (!hidden.Contains(queue))
                    hidden.Add(queue);

                continue;
            }

            if (Describe(change, queue is null ? null : shownQueues[queue], moment) is not { } text)
                continue;

            lines.Add(queue is not null && withQueuePrefix ? $"{TextFormat.Queue(queue)}, {LowerFirst(text)}" : text);
        }

        lines.AddRange(hidden.Select(queue => $"Підчерга {TextFormat.Queue(queue)}: є зміни"));

        return lines;
    }

    private static string? Describe(ScheduleChange change, QueueSchedule? queue, Moment moment) => change switch
    {
        OutageChanged changed => $"{moment.DayWord(changed.Date)}: {ChangedOutage(changed)}",
        OutageAdded added => $"{moment.DayWord(added.Date)}: нове відключення {TextFormat.Span(added.Interval)}",
        OutageRemoved removed => $"{moment.DayWord(removed.Date)}: скасовано {TextFormat.Span(removed.Interval)}",
        DayPublished published => $"{moment.DayWord(published.Date)} опубліковано: {Outages(queue!, published.Date)}",
        DayWithdrawn withdrawn => $"{moment.DayWord(withdrawn.Date)}: графік знято",
        QueueAdded or QueueRemoved or AddressOutageChanged => null,
        _ => throw new ArgumentOutOfRangeException(nameof(change), $"The change kind {change.GetType().Name} is not known."),
    };

    private static string ChangedOutage(OutageChanged change)
    {
        var (previous, current) = (change.Previous, change.Current);

        if (previous.Start == current.Start)
            return $"відключення до {TextFormat.Time(current.End)} замість {TextFormat.Time(previous.End)}";

        if (previous.End == current.End)
            return $"відключення з {TextFormat.Time(current.Start)} замість {TextFormat.Time(previous.Start)}";

        return $"відключення {TextFormat.Span(current)} замість {TextFormat.Span(previous)}";
    }

    private static string Outages(QueueSchedule queue, DateOnly date)
    {
        var day = queue.Today.Date == date ? queue.Today : queue.Tomorrow;
        var outages = day?.Intervals
            .Where(interval => interval.State == PowerState.Off)
            .Select(TextFormat.Span)
            .ToArray() ?? [];

        return outages.Length == 0 ? "без відключень" : $"відключення {string.Join(", ", outages)}";
    }

    private static string LowerFirst(string text) => char.ToLower(text[0], System.Globalization.CultureInfo.InvariantCulture) + text[1..];
}
