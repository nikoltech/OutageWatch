namespace OutageWatch.Core.Domain;

/// <summary>DaySchedule is one day of hourly slots in Kyiv local time; hour 1 is 00:00-01:00.</summary>
/// <exception cref="ArgumentException">Hours does not hold exactly 24 slots.</exception>
public sealed record DaySchedule(DateOnly Date, IReadOnlyList<HourSlot> Hours)
{
    private const int HoursPerDay = 24;
    private static readonly TimeSpan HalfHour = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan EndOfDay = TimeSpan.FromHours(HoursPerDay);

    public IReadOnlyList<HourSlot> Hours { get; } = Hours.Count == HoursPerDay
        ? Hours
        : throw new ArgumentException($"A day schedule must have exactly {HoursPerDay} hours, but got {Hours.Count}.", nameof(Hours));

    /// <summary>Intervals are the maximal runs of one power state; they cover 00:00-24:00 without gaps.</summary>
    public IReadOnlyList<Interval> Intervals
    {
        get
        {
            var halves = Hours.SelectMany(HalvesOf).ToArray();
            List<Interval> intervals = [];
            var runStart = 0;

            for (var half = 1; half <= halves.Length; half++)
            {
                if (half < halves.Length && halves[half] == halves[runStart])
                    continue;

                intervals.Add(new Interval(HalfHour * runStart, HalfHour * half, halves[runStart]));
                runStart = half;
            }

            return intervals;
        }
    }

    /// <summary>IntervalAt returns the interval containing the moment; a boundary belongs to the interval starting there.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The time is outside [00:00, 24:00).</exception>
    public Interval IntervalAt(TimeSpan time)
    {
        if (time < TimeSpan.Zero || time >= EndOfDay)
            throw new ArgumentOutOfRangeException(nameof(time), time, "The time must be within [00:00, 24:00).");

        return Intervals.First(interval => time < interval.End);
    }

    private static PowerState[] HalvesOf(HourSlot slot) => slot switch
    {
        HourSlot.Yes => [PowerState.On, PowerState.On],
        HourSlot.No => [PowerState.Off, PowerState.Off],
        HourSlot.First => [PowerState.Off, PowerState.On],
        HourSlot.Second => [PowerState.On, PowerState.Off],
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "The hour slot is not a known value."),
    };
}
