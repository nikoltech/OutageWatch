namespace OutageWatch.Core.Domain;

public abstract record ScheduleChange;

public sealed record QueueAdded(QueueId Queue) : ScheduleChange;

public sealed record QueueRemoved(QueueId Queue) : ScheduleChange;

public sealed record DayPublished(QueueId Queue, DateOnly Date) : ScheduleChange;

public sealed record DayWithdrawn(QueueId Queue, DateOnly Date) : ScheduleChange;

public sealed record OutageAdded(QueueId Queue, DateOnly Date, Interval Interval) : ScheduleChange;

public sealed record OutageRemoved(QueueId Queue, DateOnly Date, Interval Interval) : ScheduleChange;

public sealed record OutageChanged(QueueId Queue, DateOnly Date, Interval Previous, Interval Current) : ScheduleChange;

public sealed record AddressOutageChanged(AddressOutage? Previous, AddressOutage? Current) : ScheduleChange;
