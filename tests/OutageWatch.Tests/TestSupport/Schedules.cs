using OutageWatch.Core.Domain;

namespace OutageWatch.Tests.TestSupport;

internal static class Schedules
{
    public static readonly QueueId Queue = new("GPV9.9");
    public static readonly QueueId OtherQueue = new("GPV9.8");
    public static readonly QueueId ThirdQueue = new("GPV9.7");
    public static readonly DateOnly FirstDay = new(2031, 3, 10);
    public static readonly DateOnly SecondDay = FirstDay.AddDays(1);
    public static readonly DateOnly ThirdDay = FirstDay.AddDays(2);
    public static readonly DateTime UpdatedAt = new(2031, 3, 10, 12, 0, 0);

    public static readonly AddressOutage Outage = new("Type A", "Reason A", new DateTime(2031, 3, 10, 8, 0, 0), null);

    public static DaySchedule Day(DateOnly date, params (int Hour, HourSlot Slot)[] slots)
    {
        var hours = Enumerable.Repeat(HourSlot.Yes, 24).ToArray();

        foreach (var (hour, slot) in slots)
            hours[hour - 1] = slot;

        return new DaySchedule(date, hours);
    }

    public static DaySchedule DayOff(DateOnly date, params int[] hours) =>
        Day(date, [.. hours.Select(hour => (hour, HourSlot.No))]);

    public static Snapshot SnapshotOf(
        DaySchedule today,
        DaySchedule? tomorrow = null,
        AddressOutage? addressOutage = null,
        DateTime? updatedAt = null,
        QueueId? queue = null) =>
        SnapshotOf([QueueOf(today, tomorrow, queue)], addressOutage, updatedAt);

    public static Snapshot SnapshotOf(
        IReadOnlyList<QueueSchedule> queues,
        AddressOutage? addressOutage = null,
        DateTime? updatedAt = null) =>
        new(queues, addressOutage, updatedAt ?? UpdatedAt);

    public static QueueSchedule QueueOf(DaySchedule today, DaySchedule? tomorrow = null, QueueId? queue = null) =>
        new(queue ?? Queue, today, tomorrow);

    public static Interval Off(double startHour, double endHour) => IntervalOf(startHour, endHour, PowerState.Off);

    public static Interval On(double startHour, double endHour) => IntervalOf(startHour, endHour, PowerState.On);

    private static Interval IntervalOf(double startHour, double endHour, PowerState state) =>
        new(TimeSpan.FromHours(startHour), TimeSpan.FromHours(endHour), state);
}
