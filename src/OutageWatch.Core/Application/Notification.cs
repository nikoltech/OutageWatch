using OutageWatch.Core.Domain;

namespace OutageWatch.Core.Application;

/// <summary>Notification is what a run tells the owner, as data without markup; channels render it.</summary>
public abstract record Notification(DateTimeOffset CheckedAt)
{
    public sealed record CurrentSchedule(Snapshot Snapshot, DateTimeOffset CheckedAt) : Notification(CheckedAt);

    public sealed record ScheduleChanged(
        Snapshot Current,
        IReadOnlyList<ScheduleChange> Changes,
        DateTimeOffset CheckedAt) : Notification(CheckedAt);

    public sealed record QueuesChanged(
        IReadOnlyList<QueueId> Previous,
        IReadOnlyList<QueueId> Current,
        DateTimeOffset CheckedAt) : Notification(CheckedAt);

    /// <summary>UnscheduledOutage announces an address outage that appeared or changed.</summary>
    public sealed record UnscheduledOutage(AddressOutage Outage, DateTimeOffset CheckedAt) : Notification(CheckedAt);

    /// <summary>UnscheduledOutageEnded announces that the address outage is gone from the snapshot.</summary>
    public sealed record UnscheduledOutageEnded(DateTimeOffset CheckedAt) : Notification(CheckedAt);

    /// <summary>SourceUnavailable announces a failure streak; Failure is any result but Ok.</summary>
    public sealed record SourceUnavailable(
        SourceResult Failure,
        DateTimeOffset Since,
        DateTimeOffset CheckedAt) : Notification(CheckedAt);

    public sealed record SourceRecovered(DateTimeOffset Since, DateTimeOffset CheckedAt) : Notification(CheckedAt);
}
