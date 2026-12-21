namespace OutageWatch.Core.Domain;

public static class SnapshotDiff
{
    /// <summary>Compare lists the changes between two snapshots: removed and added queues, then shared queues in the new order, then the address change.</summary>
    public static IReadOnlyList<ScheduleChange> Compare(Snapshot previous, Snapshot current)
    {
        var previousQueues = previous.Queues.ToDictionary(queue => queue.Queue);
        var currentQueues = current.Queues.ToDictionary(queue => queue.Queue);
        List<ScheduleChange> changes = [];

        changes.AddRange(previousQueues.Keys
            .Where(queue => !currentQueues.ContainsKey(queue))
            .Select(queue => new QueueRemoved(queue)));

        changes.AddRange(currentQueues.Keys
            .Where(queue => !previousQueues.ContainsKey(queue))
            .Select(queue => new QueueAdded(queue)));

        foreach (var queue in current.Queues.Where(queue => previousQueues.ContainsKey(queue.Queue)))
            changes.AddRange(QueueChanges(previousQueues[queue.Queue], queue));

        if (AddressOutageDiffers(previous.AddressOutage, current.AddressOutage))
            changes.Add(new AddressOutageChanged(previous.AddressOutage, current.AddressOutage));

        return changes;
    }

    // Type is a DTEK code the reader never sees, so changing it alone is not a change
    private static bool AddressOutageDiffers(AddressOutage? previous, AddressOutage? current)
    {
        if (previous is null || current is null)
            return previous != current;

        return previous.Reason != current.Reason || previous.Start != current.Start || previous.End != current.End;
    }

    private static IEnumerable<ScheduleChange> QueueChanges(QueueSchedule previous, QueueSchedule current)
    {
        var previousDays = DaysOf(previous);
        var currentDays = DaysOf(current);

        return previousDays.Keys
            .Union(currentDays.Keys)
            .Order()
            .SelectMany(date => DayChanges(
                current.Queue,
                date,
                previousDays.GetValueOrDefault(date),
                currentDays.GetValueOrDefault(date),
                current.Today.Date));
    }

    private static Dictionary<DateOnly, DaySchedule> DaysOf(QueueSchedule schedule) =>
        new[] { schedule.Today, schedule.Tomorrow }
            .OfType<DaySchedule>()
            .ToDictionary(day => day.Date);

    private static IEnumerable<ScheduleChange> DayChanges(
        QueueId queue,
        DateOnly date,
        DaySchedule? previous,
        DaySchedule? current,
        DateOnly currentToday) => (previous, current) switch
    {
        (null, not null) => [new DayPublished(queue, date)],

        // an earlier date missing from the new snapshot is a past day, not a withdrawal
        (not null, null) when date > currentToday => [new DayWithdrawn(queue, date)],
        (not null, not null) => OutageChanges(queue, date, previous, current),
        _ => [],
    };

    private static IEnumerable<ScheduleChange> OutageChanges(
        QueueId queue,
        DateOnly date,
        DaySchedule previous,
        DaySchedule current)
    {
        var previousOff = OffIntervals(previous);
        var currentOff = OffIntervals(current);
        List<(TimeSpan Start, ScheduleChange Change)> changes = [];

        foreach (var interval in currentOff)
        {
            var overlapped = previousOff.Where(old => Overlap(old, interval)).ToList();

            if (overlapped.Count == 0)
                changes.Add((interval.Start, new OutageAdded(queue, date, interval)));
            else if (overlapped is not [var single] || single != interval)
                changes.Add((interval.Start, new OutageChanged(queue, date, Span(overlapped), interval)));
        }

        foreach (var interval in previousOff.Where(old => !currentOff.Any(now => Overlap(old, now))))
            changes.Add((interval.Start, new OutageRemoved(queue, date, interval)));

        return changes
            .OrderBy(change => change.Start)
            .Select(change => change.Change);
    }

    private static List<Interval> OffIntervals(DaySchedule schedule) =>
        schedule.Intervals.Where(interval => interval.State == PowerState.Off).ToList();

    private static bool Overlap(Interval first, Interval second) =>
        first.Start < second.End && second.Start < first.End;

    private static Interval Span(List<Interval> intervals) =>
        new(intervals.Min(interval => interval.Start), intervals.Max(interval => interval.End), PowerState.Off);
}
