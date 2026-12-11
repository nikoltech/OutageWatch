using OutageWatch.Core.Domain;

namespace OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

/// <summary>ScheduleText words the schedule message: the state now, the days of the first two queues, then the list of changes.</summary>
internal static class ScheduleText
{
    private const int ShownQueues = 2;
    private const string ChangeMark = "❗";
    private const string Separator = " · ";
    private static readonly TimeSpan EndOfDay = TimeSpan.FromHours(24);

    private readonly record struct State(PowerState Power, string Until);

    public static StyledText Current(Snapshot snapshot, DateTimeOffset checkedAt, TimeZoneInfo zone) =>
        Build("Графік відключень", snapshot, [], Moment.Of(checkedAt, zone), withChangeList: false);

    public static StyledText Changed(
        Snapshot snapshot,
        IReadOnlyList<ScheduleChange> changes,
        DateTimeOffset checkedAt,
        TimeZoneInfo zone) =>
        Build("Графік змінився", snapshot, changes, Moment.Of(checkedAt, zone), withChangeList: true);

    private static StyledText Build(
        string title,
        Snapshot snapshot,
        IReadOnlyList<ScheduleChange> changes,
        Moment moment,
        bool withChangeList)
    {
        var shown = snapshot.Queues.Take(ShownQueues).ToArray();
        var summary = withChangeList ? ChangeSummary.Lines(shown, changes, moment) : [];
        List<TextLine> main = [];

        if (shown.Length == 1 && StateNow(shown[0], moment) is { } state)
            main.Add(new TextLine([new TextSpan($"{Marker(state.Power)} ", SpanRole.Normal), new TextSpan(Sentence(state), SpanRole.Heading)]));

        main.Add(new TextLine([
            new TextSpan("📅 ", SpanRole.Normal),
            new TextSpan(title, SpanRole.Heading),
            new TextSpan($"{Separator}{TextFormat.DateWithWeekday(moment.Date)}", SpanRole.Normal),
        ]));
        main.AddRange(AddressLines(snapshot.AddressOutage, changes));

        foreach (var queue in shown)
        {
            main.Add(TextLine.Blank);
            main.AddRange(QueueLines(queue, changes, moment, includeState: shown.Length > 1));
        }

        List<TextBlock> blocks = [];

        if (summary.Count > 0)
        {
            main.Add(TextLine.Blank);
            blocks.Add(new TextBlock(main));
            blocks.Add(new TextBlock([TextLine.Of("Що змінилося:", SpanRole.Heading), .. summary.Select(line => TextLine.Of($"• {line}"))], Collapsible: true));
        }
        else
        {
            blocks.Add(new TextBlock(main));
        }

        blocks.Add(new TextBlock([.. TailLines(snapshot)]));

        return new StyledText(blocks);
    }

    private static IEnumerable<TextLine> TailLines(Snapshot snapshot)
    {
        yield return TextLine.Blank;

        if (snapshot.Queues.Count > ShownQueues)
            yield return TextLine.Of($"Усі підчерги будинку: {TextFormat.Queues(snapshot.Queues.Select(queue => queue.Queue))}");

        yield return TextLine.Of($"ДТЕК Одеса, оновлено {TextFormat.Date(snapshot.UpdatedAt)} о {TextFormat.Time(snapshot.UpdatedAt)}", SpanRole.Muted);
    }

    private static IEnumerable<TextLine> AddressLines(AddressOutage? outage, IReadOnlyList<ScheduleChange> changes)
    {
        if (outage is null)
            return [];

        var change = changes.OfType<AddressOutageChanged>().FirstOrDefault();
        var until = outage.End is { } end ? $" до {TextFormat.Time(end)} {TextFormat.Date(end)}" : "";
        var mark = change switch
        {
            { Previous: null } => $"{Separator}{ChangeMark}нове",
            not null => $"{Separator}{ChangeMark}змінилося",
            _ => "",
        };

        TextLine summary = new([
            new TextSpan("⚠️ ", SpanRole.Normal),
            new TextSpan($"Відключення{until}", SpanRole.Heading),
            new TextSpan(mark, SpanRole.Normal),
        ]);

        return [summary, TextLine.Blank, TextLine.Of(outage.Reason)];
    }

    private static IEnumerable<TextLine> QueueLines(
        QueueSchedule queue,
        IReadOnlyList<ScheduleChange> changes,
        Moment moment,
        bool includeState)
    {
        var queueChanges = changes.Where(change => ChangeSummary.QueueOf(change) == queue.Queue).ToArray();
        var name = $"Підчерга {TextFormat.Queue(queue.Queue)}";

        yield return TextLine.Of(includeState && StateNow(queue, moment) is { } state ? $"{name}{Separator}{Marker(state.Power)} {Sentence(state).ToLowerInvariant()}" : name, SpanRole.Heading);

        foreach (var line in DayLines(queue.Today, queueChanges, moment))
            yield return line;

        yield return TextLine.Blank;

        if (queue.Tomorrow is { } tomorrow)
        {
            foreach (var line in DayLines(tomorrow, queueChanges, moment))
                yield return line;
        }
        else
        {
            yield return TextLine.Of("Завтра — ще не опублікований.");
        }
    }

    private static State? StateNow(QueueSchedule queue, Moment moment)
    {
        var day = new[] { queue.Today, queue.Tomorrow }.FirstOrDefault(day => day?.Date == moment.Date);

        if (day is null)
            return null;

        var interval = day.IntervalAt(moment.Time);

        return new State(interval.State, interval.End == EndOfDay ? "до кінця дня" : $"до {TextFormat.Time(interval.End)}");
    }

    private static string Sentence(State state) => $"{(state.Power == PowerState.Off ? "Світла немає" : "Світло є")} {state.Until}";

    private static string Marker(PowerState power) => power == PowerState.Off ? "🔴" : "🟢";

    private static IEnumerable<TextLine> DayLines(DaySchedule day, IReadOnlyList<ScheduleChange> changes, Moment moment)
    {
        var published = changes.OfType<DayPublished>().Any(change => change.Date == day.Date);
        var (word, date) = moment.DayHeading(day.Date);
        var mark = published ? $"{Separator}{ChangeMark}опубліковано" : "";
        List<TextSpan> heading = [new(word, SpanRole.Heading), new($", {date}{mark}", SpanRole.Normal)];

        yield return new TextLine(heading);

        foreach (var interval in day.Intervals)
            yield return IntervalLine(interval, day.Date, changes, moment);
    }

    private static TextLine IntervalLine(Interval interval, DateOnly date, IReadOnlyList<ScheduleChange> changes, Moment moment)
    {
        var role = RoleOf(interval, date, moment);
        var text = $"{ChangeSummary.Span(interval)}{Separator}{TextFormat.Duration(interval.Duration)}";
        List<TextSpan> spans =
        [
            new TextSpan($"{Marker(interval.State)} ", SpanRole.Normal),
            new TextSpan(text, role),
        ];

        if (changes.OfType<OutageAdded>().Any(change => change.Date == date && change.Interval == interval))
            spans.Add(new TextSpan($"{Separator}{ChangeMark}нове", SpanRole.Normal));

        if (changes.OfType<OutageChanged>().FirstOrDefault(change => change.Date == date && change.Current == interval) is { } changed)
            spans.Add(new TextSpan($"{Separator}{ChangeMark}було {ChangeSummary.Span(changed.Previous)}", SpanRole.Normal));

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
}
