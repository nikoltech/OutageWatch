using System.Globalization;
using OutageWatch.Core.Domain;

namespace OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

internal static class TextFormat
{
    private const string QueuePrefix = "GPV";
    private static readonly CultureInfo Culture = new("uk-UA");

    public static string Time(TimeSpan time) => $"{(int)time.TotalHours:00}:{time.Minutes:00}";

    public static string Time(DateTime time) => time.ToString("HH:mm", Culture);

    public static string Date(DateOnly date) => date.ToString("d MMMM", Culture);

    public static string Date(DateTime date) => date.ToString("d MMMM", Culture);

    public static string Weekday(DateOnly date) => date.ToString("dddd", Culture);

    public static string DateWithWeekday(DateOnly date) => date.ToString("dddd, d MMMM", Culture);

    public static string Queue(QueueId queue) => queue.Value[QueuePrefix.Length..];

    public static string Queues(IEnumerable<QueueId> queues) => string.Join(", ", queues.Select(Queue));

    public static string Span(Interval interval) => $"{Time(interval.Start)} – {Time(interval.End)}";

    public static string Duration(TimeSpan duration)
    {
        var hours = (int)duration.TotalHours;
        var parts = new List<string>();

        if (hours > 0)
            parts.Add($"{hours} год");

        if (duration.Minutes > 0)
            parts.Add($"{duration.Minutes} хв");

        return string.Join(' ', parts);
    }
}
