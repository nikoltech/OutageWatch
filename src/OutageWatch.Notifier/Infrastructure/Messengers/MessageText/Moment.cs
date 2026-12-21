namespace OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

/// <summary>Moment is "now" in the schedule's time zone, split into the day and the time of day.</summary>
internal readonly record struct Moment(DateOnly Date, TimeSpan Time)
{
    public static Moment Of(DateTimeOffset checkedAt, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(checkedAt, zone);

        return new Moment(DateOnly.FromDateTime(local.DateTime), local.TimeOfDay);
    }

    /// <summary>IsAtOrAfter tells whether this moment is not earlier than a time given in the schedule's time zone.</summary>
    public bool IsAtOrAfter(DateTime time)
    {
        var day = DateOnly.FromDateTime(time);

        return day < Date || (day == Date && time.TimeOfDay <= Time);
    }

    /// <summary>DayWord names a day as the reader would: today, tomorrow, or the weekday with the date.</summary>
    public string DayWord(DateOnly day) => day == Date ? "Сьогодні"
        : day == Date.AddDays(1) ? "Завтра"
        : TextFormat.DateWithWeekday(day);

    /// <summary>DayHeading splits a day's heading into the word that stands out and the date after it.</summary>
    public (string Word, string Date) DayHeading(DateOnly day) => day == Date || day == Date.AddDays(1)
        ? (DayWord(day), TextFormat.Date(day))
        : (TextFormat.Weekday(day), TextFormat.Date(day));
}
