using OutageWatch.Core.Domain;

namespace OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

/// <summary>ScheduleText words the schedule message: the state now, the days of the first two queues and what changed.</summary>
internal static class ScheduleText
{
    private const int ShownQueues = 2;
    private static readonly TimeSpan EndOfDay = TimeSpan.FromHours(24);

    private readonly record struct Moment(DateOnly Date, TimeSpan Time);

    public static StyledText Current(Snapshot snapshot, DateTimeOffset checkedAt, TimeZoneInfo zone) =>
        Build("📅 Графік відключень", snapshot, [], MomentOf(checkedAt, zone));

    public static StyledText Changed(
        Snapshot snapshot,
        IReadOnlyList<ScheduleChange> changes,
        DateTimeOffset checkedAt,
        TimeZoneInfo zone)
    {
        var moment = MomentOf(checkedAt, zone);

        return Build($"📅 Графік змінився · {TextFormat.DateWithWeekday(moment.Date)}", snapshot, changes, moment);
    }

    private static StyledText Build(string title, Snapshot snapshot, IReadOnlyList<ScheduleChange> changes, Moment moment)
    {
        List<TextLine> lines = [TextLine.Of(title)];
        lines.AddRange(AddressLines(snapshot.AddressOutage, changes));

        var shown = snapshot.Queues.Take(ShownQueues).ToArray();

        foreach (var queue in shown)
        {
            lines.Add(TextLine.Blank);
            lines.AddRange(QueueLines(queue, changes, moment));
        }

        lines.AddRange(OtherQueuesLines(snapshot, shown, changes));
        lines.Add(TextLine.Blank);
        lines.Add(TextLine.Of($"ДТЕК Одеса, оновлено {TextFormat.Date(snapshot.UpdatedAt)} о {TextFormat.Time(snapshot.UpdatedAt)}"));

        return new StyledText(lines);
    }

    private static Moment MomentOf(DateTimeOffset checkedAt, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(checkedAt, zone);

        return new Moment(DateOnly.FromDateTime(local.DateTime), local.TimeOfDay);
    }

    private static IEnumerable<TextLine> AddressLines(AddressOutage? current, IReadOnlyList<ScheduleChange> changes)
    {
        var change = changes.OfType<AddressOutageChanged>().FirstOrDefault();

        if (change is { Current: null })
            return [TextLine.Of("✅ Відключення за адресою скінчилось")];

        if (change is { Current: { } started })
            return [TextLine.Of($"{AddressText(started)} 🆕")];

        return current is null ? [] : [TextLine.Of(AddressText(current))];
    }

    private static string AddressText(AddressOutage outage)
    {
        var until = outage.End is { } end ? $", до {TextFormat.Time(end)} {TextFormat.Date(end)}" : "";

        return $"⚠️ Відключення за адресою: {outage.Type}, {outage.Reason}{until}";
    }

    private static IEnumerable<TextLine> QueueLines(QueueSchedule queue, IReadOnlyList<ScheduleChange> changes, Moment moment)
    {
        var queueChanges = changes.Where(change => QueueOf(change) == queue.Queue).ToArray();

        yield return TextLine.Of($"Підчерга {TextFormat.Queue(queue.Queue)}");

        if (StateNow(queue, moment) is { } state)
            yield return TextLine.Of(state);

        foreach (var line in DayLines("Сьогодні", queue.Today, queueChanges, moment))
            yield return line;

        if (queue.Tomorrow is { } tomorrow)
        {
            foreach (var line in DayLines("Завтра", tomorrow, queueChanges, moment))
                yield return line;
        }
        else
        {
            var withdrawn = queueChanges.OfType<DayWithdrawn>().Any(change => change.Date == queue.Today.Date.AddDays(1));

            yield return TextLine.Of(withdrawn ? "Завтра: графік знято" : "Завтра — ще не опублікований.");
        }
    }

    private static string? StateNow(QueueSchedule queue, Moment moment)
    {
        var day = new[] { queue.Today, queue.Tomorrow }.FirstOrDefault(day => day?.Date == moment.Date);

        if (day is null)
            return null;

        var interval = day.IntervalAt(moment.Time);
        var until = interval.End == EndOfDay ? "до кінця дня" : $"до {TextFormat.Time(interval.End)}";

        return interval.State == PowerState.Off ? $"🔴 Світла немає {until}" : $"🟢 Світло є {until}";
    }

    private static IEnumerable<TextLine> DayLines(
        string label,
        DaySchedule day,
        IReadOnlyList<ScheduleChange> changes,
        Moment moment)
    {
        var published = changes.OfType<DayPublished>().Any(change => change.Date == day.Date);

        yield return TextLine.Of($"{label}, {TextFormat.Date(day.Date)}{(published ? " · 🆕" : "")}");

        foreach (var interval in day.Intervals)
            yield return IntervalLine(interval, day.Date, changes, moment);

        foreach (var removed in changes.OfType<OutageRemoved>().Where(change => change.Date == day.Date))
            yield return TextLine.Of($"❌ Скасовано: {TextFormat.Time(removed.Interval.Start)} – {TextFormat.Time(removed.Interval.End)}");
    }

    private static TextLine IntervalLine(Interval interval, DateOnly date, IReadOnlyList<ScheduleChange> changes, Moment moment)
    {
        var marker = interval.State == PowerState.Off ? "🔴" : "🟢";
        var text = $"{marker} {TextFormat.Time(interval.Start)} – {TextFormat.Time(interval.End)} · {TextFormat.Duration(interval.Duration)}";
        List<TextSpan> spans = [new(text, RoleOf(interval, date, moment))];

        if (changes.OfType<OutageAdded>().Any(change => change.Date == date && change.Interval == interval))
            spans.Add(new TextSpan(" · 🆕", SpanRole.Normal));

        if (changes.OfType<OutageChanged>().FirstOrDefault(change => change.Date == date && change.Current == interval) is { } changed)
        {
            var was = $"{TextFormat.Time(changed.Previous.Start)} – {TextFormat.Time(changed.Previous.End)}";
            spans.Add(new TextSpan($" · було {was}", SpanRole.Normal));
        }

        return new TextLine(spans);
    }

    private static SpanRole RoleOf(Interval interval, DateOnly date, Moment moment)
    {
        if (date != moment.Date)
            return date < moment.Date ? SpanRole.Past : SpanRole.Normal;

        if (interval.End <= moment.Time)
            return SpanRole.Past;

        return interval.Start <= moment.Time ? SpanRole.Current : SpanRole.Normal;
    }

    private static IEnumerable<TextLine> OtherQueuesLines(
        Snapshot snapshot,
        IReadOnlyList<QueueSchedule> shown,
        IReadOnlyList<ScheduleChange> changes)
    {
        if (snapshot.Queues.Count > ShownQueues)
            yield return TextLine.Of($"Усі підчерги будинку: {TextFormat.Queues(snapshot.Queues.Select(queue => queue.Queue))}");

        var shownIds = shown.Select(queue => queue.Queue).ToHashSet();
        var hidden = changes
            .Where(change => change is not (QueueAdded or QueueRemoved))
            .Select(QueueOf)
            .OfType<QueueId>()
            .Where(queue => !shownIds.Contains(queue))
            .Distinct()
            .ToArray();

        if (hidden.Length > 0)
            yield return TextLine.Of($"Зміни є також у підчергах: {TextFormat.Queues(hidden)}");
    }

    private static QueueId? QueueOf(ScheduleChange change) => change switch
    {
        QueueAdded added => added.Queue,
        QueueRemoved removed => removed.Queue,
        DayPublished published => published.Queue,
        DayWithdrawn withdrawn => withdrawn.Queue,
        OutageAdded added => added.Queue,
        OutageRemoved removed => removed.Queue,
        OutageChanged changed => changed.Queue,
        _ => null,
    };
}
