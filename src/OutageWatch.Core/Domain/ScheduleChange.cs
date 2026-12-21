namespace OutageWatch.Core.Domain;

public abstract record ScheduleChange;

public sealed record QueueAdded(QueueId Queue) : ScheduleChange;

public sealed record QueueRemoved(QueueId Queue) : ScheduleChange;

/// <summary>QueueScheduleChange is a change inside one sub-queue's schedule; an added or removed sub-queue is not one.</summary>
public abstract record QueueScheduleChange(QueueId Queue) : ScheduleChange;

public sealed record DayPublished(QueueId Queue, DateOnly Date) : QueueScheduleChange(Queue);

public sealed record DayWithdrawn(QueueId Queue, DateOnly Date) : QueueScheduleChange(Queue);

public sealed record OutageAdded(QueueId Queue, DateOnly Date, Interval Interval) : QueueScheduleChange(Queue);

public sealed record OutageRemoved(QueueId Queue, DateOnly Date, Interval Interval) : QueueScheduleChange(Queue);

public sealed record OutageChanged(QueueId Queue, DateOnly Date, Interval Previous, Interval Current) : QueueScheduleChange(Queue);

public sealed record AddressOutageChanged(AddressOutage? Previous, AddressOutage? Current) : ScheduleChange;
