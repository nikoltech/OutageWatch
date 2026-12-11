using OutageWatch.Core.Domain;

namespace OutageWatch.Core.Application;

/// <summary>Notification is what a run tells the owner, as data without markup; channels render it.</summary>
public abstract record Notification
{
    private Notification()
    {
    }

    /// <summary>CheckedAt is the moment of the check that produced the notification.</summary>
    public abstract DateTimeOffset CheckedAt { get; init; }

    public sealed record CurrentSchedule(Snapshot Snapshot, DateTimeOffset CheckedAt) : Notification;

    public sealed record ScheduleChanged(
        Snapshot Current,
        IReadOnlyList<ScheduleChange> Changes,
        DateTimeOffset CheckedAt) : Notification;

    public sealed record QueuesChanged(
        IReadOnlyList<QueueId> Previous,
        IReadOnlyList<QueueId> Current,
        DateTimeOffset CheckedAt) : Notification;

    /// <summary>SourceUnavailable announces a failure streak; Failure is any result but Ok.</summary>
    public sealed record SourceUnavailable(
        SourceResult Failure,
        DateTimeOffset Since,
        DateTimeOffset CheckedAt) : Notification;

    public sealed record SourceRecovered(DateTimeOffset Since, DateTimeOffset CheckedAt) : Notification;
}
