namespace OutageWatch.Core.Domain;

public abstract record ScheduleChange;

public sealed record DayPublished(DateOnly Date) : ScheduleChange;

public sealed record DayWithdrawn(DateOnly Date) : ScheduleChange;

public sealed record OutageAdded(DateOnly Date, Interval Interval) : ScheduleChange;

public sealed record OutageRemoved(DateOnly Date, Interval Interval) : ScheduleChange;

public sealed record OutageChanged(DateOnly Date, Interval Previous, Interval Current) : ScheduleChange;

public sealed record AddressOutageChanged(AddressOutage? Previous, AddressOutage? Current) : ScheduleChange;
