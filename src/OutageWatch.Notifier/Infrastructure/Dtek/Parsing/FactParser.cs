using System.Globalization;
using System.Text.Json;
using OutageWatch.Core.Domain;

namespace OutageWatch.Notifier.Infrastructure.Dtek.Parsing;

internal sealed record FactData(IReadOnlyList<QueueSchedule> Queues, DateTime UpdatedAt);

internal static class FactParser
{
    private const int HoursPerDay = 24;
    private const string UpdateFormat = "dd.MM.yyyy HH:mm";

    /// <summary>Parse reads the given queues from <c>DisconSchedule.fact</c>: today and, if published, tomorrow.</summary>
    public static Parsed<FactData> Parse(string factJson, IReadOnlyList<QueueId> queues, TimeZoneInfo zone)
    {
        try
        {
            using var document = JsonDocument.Parse(factJson);
            return ParseRoot(document.RootElement, queues, zone);
        }
        catch (JsonException)
        {
            return Fail(DtekFailure.FactUnreadable);
        }
    }

    private static Parsed<FactData> ParseRoot(JsonElement root, IReadOnlyList<QueueId> queues, TimeZoneInfo zone)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("data", out var data)
            || data.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("today", out var todayKey)
            || todayKey.ValueKind != JsonValueKind.Number
            || !todayKey.TryGetInt64(out var todayUnix)
            || DateOf(todayUnix, zone) is not { } todayDate)
            return Fail(DtekFailure.FactUnreadable);

        var update = root.TryGetProperty("update", out var updateElement) && updateElement.ValueKind == JsonValueKind.String
            ? updateElement.GetString()!
            : "";

        if (!DateTime.TryParseExact(update, UpdateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var updatedAt))
            return Fail(DtekFailure.BadDate, update);

        var days = DaysOf(data, zone);
        if (!days.TryGetValue(todayDate, out var todayElement))
            return Fail(DtekFailure.TodayMissing);

        var hasTomorrow = days.TryGetValue(todayDate.AddDays(1), out var tomorrowElement);
        List<QueueSchedule> schedules = [];

        foreach (var queue in queues)
        {
            var today = ReadDay(todayElement, todayDate, queue);
            if (today is not Parsed<DaySchedule>.Success { Value: var todaySchedule })
                return FailureOf(today);

            DaySchedule? tomorrowSchedule = null;
            if (hasTomorrow)
            {
                var tomorrow = ReadDay(tomorrowElement, todayDate.AddDays(1), queue);
                if (tomorrow is not Parsed<DaySchedule>.Success { Value: var readTomorrow })
                    return FailureOf(tomorrow);

                tomorrowSchedule = readTomorrow;
            }

            schedules.Add(new QueueSchedule(queue, todaySchedule, tomorrowSchedule));
        }

        return new Parsed<FactData>.Success(new FactData(schedules, updatedAt));
    }

    private static Dictionary<DateOnly, JsonElement> DaysOf(JsonElement data, TimeZoneInfo zone)
    {
        Dictionary<DateOnly, JsonElement> days = [];

        foreach (var day in data.EnumerateObject())
        {
            if (long.TryParse(day.Name, CultureInfo.InvariantCulture, out var unix) && DateOf(unix, zone) is { } date)
                days.TryAdd(date, day.Value);
        }

        return days;
    }

    private static Parsed<DaySchedule> ReadDay(JsonElement day, DateOnly date, QueueId queue)
    {
        if (day.ValueKind != JsonValueKind.Object
            || !day.TryGetProperty(queue.Value, out var hours)
            || hours.ValueKind != JsonValueKind.Object)
            return new Parsed<DaySchedule>.Failure(DtekFailure.QueueMissing);

        if (hours.EnumerateObject().Count() != HoursPerDay)
            return new Parsed<DaySchedule>.Failure(DtekFailure.BadHours);

        var slots = new HourSlot[HoursPerDay];

        for (var hour = 1; hour <= HoursPerDay; hour++)
        {
            if (!hours.TryGetProperty(hour.ToString(CultureInfo.InvariantCulture), out var value)
                || value.ValueKind != JsonValueKind.String)
                return new Parsed<DaySchedule>.Failure(DtekFailure.BadHours);

            if (SlotOf(value.GetString()) is not { } slot)
                return new Parsed<DaySchedule>.Failure(DtekFailure.BadHourValue);

            slots[hour - 1] = slot;
        }

        return new Parsed<DaySchedule>.Success(new DaySchedule(date, slots));
    }

    private static HourSlot? SlotOf(string? value) => value switch
    {
        "yes" => HourSlot.Yes,
        "no" => HourSlot.No,
        "first" => HourSlot.First,
        "second" => HourSlot.Second,
        _ => null,
    };

    // the key is midnight in the DTEK zone; a fixed 86400 step would break on the days the clocks change
    private static DateOnly? DateOf(long unixSeconds, TimeZoneInfo zone)
    {
        try
        {
            var utc = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime;
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, zone));
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static Parsed<FactData> FailureOf(Parsed<DaySchedule> day) =>
        new Parsed<FactData>.Failure(((Parsed<DaySchedule>.Failure)day).Reason);

    private static Parsed<FactData> Fail(string reason, string? rejectedDate = null) =>
        new Parsed<FactData>.Failure(reason, rejectedDate);
}
