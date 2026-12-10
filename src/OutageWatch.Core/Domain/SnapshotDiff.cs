namespace OutageWatch.Core.Domain;

public static class SnapshotDiff
{
    /// <summary>Compare lists the changes between two snapshots, ordered by date then start, with the address change last.</summary>
    /// <exception cref="ArgumentException">The snapshots belong to different queues.</exception>
    public static IReadOnlyList<ScheduleChange> Compare(Snapshot previous, Snapshot current)
    {
        if (previous.Queue != current.Queue)
            throw new ArgumentException("Snapshots of different queues cannot be compared.", nameof(current));

        var previousDays = DaysOf(previous);
        var currentDays = DaysOf(current);
        List<ScheduleChange> changes = [];

        foreach (var date in previousDays.Keys.Union(currentDays.Keys).Order())
        {
            var dayChanges = DayChanges(
                date,
                previousDays.GetValueOrDefault(date),
                currentDays.GetValueOrDefault(date),
                current.Today.Date);

            changes.AddRange(dayChanges);
        }

        if (previous.AddressOutage != current.AddressOutage)
            changes.Add(new AddressOutageChanged(previous.AddressOutage, current.AddressOutage));

        return changes;
    }

    private static Dictionary<DateOnly, DaySchedule> DaysOf(Snapshot snapshot) =>
        new[] { snapshot.Today, snapshot.Tomorrow }
            .OfType<DaySchedule>()
            .ToDictionary(day => day.Date);

    private static IEnumerable<ScheduleChange> DayChanges(
        DateOnly date,
        DaySchedule? previous,
        DaySchedule? current,
        DateOnly currentToday) => (previous, current) switch
    {
        (null, not null) => [new DayPublished(date)],

        // an earlier date missing from the new snapshot is a past day, not a withdrawal
        (not null, null) when date > currentToday => [new DayWithdrawn(date)],
        (not null, not null) => OutageChanges(date, previous, current),
        _ => [],
    };

    private static IEnumerable<ScheduleChange> OutageChanges(DateOnly date, DaySchedule previous, DaySchedule current)
    {
        var previousOff = OffIntervals(previous);
        var currentOff = OffIntervals(current);
        List<(TimeSpan Start, ScheduleChange Change)> changes = [];

        foreach (var interval in currentOff)
        {
            var overlapped = previousOff.Where(old => Overlap(old, interval)).ToList();

            if (overlapped.Count == 0)
                changes.Add((interval.Start, new OutageAdded(date, interval)));
            else if (overlapped is not [var single] || single != interval)
                changes.Add((interval.Start, new OutageChanged(date, Span(overlapped), interval)));
        }

        foreach (var interval in previousOff.Where(old => !currentOff.Any(now => Overlap(old, now))))
            changes.Add((interval.Start, new OutageRemoved(date, interval)));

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
