using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Domain;

namespace OutageWatch.Core.Application;

internal sealed class CheckScheduleUseCase(
    IScheduleSource source,
    IStateStore store,
    INotifier notifier,
    HealthPolicy health,
    IOptions<HealthOptions> healthOptions,
    TimeProvider time,
    ILogger<CheckScheduleUseCase> logger) : ICheckSchedule
{
    public async Task RunAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var state = await store.LoadAsync(ct) ?? new CheckState(LastSnapshot: null, FailingSince: null, Alerted: false);

        if (state.BlockedAt is { } blockedAt && now - blockedAt < healthOptions.Value.BlockedPause)
        {
            logger.LogInformation("Source paused after Blocked until {PausedUntil:O}", blockedAt + healthOptions.Value.BlockedPause);
            return;
        }

        var result = await source.GetAsync(ct);

        var resultKind = Describe(result);
        logger.LogInformation("Source result: {Result}", resultKind);

        var decision = health.Decide(state.FailingSince, state.Alerted, result, now);
        List<Notification> notifications = [];

        if (decision.Notification is { } healthNotification)
            notifications.Add(healthNotification);

        var snapshot = state.LastSnapshot;

        if (result is SourceResult.Ok ok)
        {
            var scheduleNotifications = ScheduleNotifications(state.LastSnapshot, ok.Snapshot, now);
            notifications.AddRange(scheduleNotifications);

            if (scheduleNotifications.Count > 0)
                snapshot = ok.Snapshot;
        }

        foreach (var notification in notifications)
        {
            if (await notifier.SendAsync(notification, ct))
                continue;

            var kind = notification.GetType().Name;
            logger.LogWarning("Sending {Notification} failed; the state is not saved", kind);
            return;
        }

        DateTimeOffset? nextBlockedAt = result is SourceResult.Blocked ? now : null;
        var next = new CheckState(snapshot, decision.FailingSince, decision.Alerted, nextBlockedAt);

        // records are not compared: a snapshot holds lists, which records compare by reference
        var changed = !ReferenceEquals(next.LastSnapshot, state.LastSnapshot)
            || next.FailingSince != state.FailingSince
            || next.Alerted != state.Alerted
            || next.BlockedAt != state.BlockedAt;

        if (changed)
            await store.SaveAsync(next, ct);
    }

    private static List<Notification> ScheduleNotifications(Snapshot? previous, Snapshot current, DateTimeOffset now)
    {
        if (previous is null)
        {
            List<Notification> first = [new Notification.CurrentSchedule(current, now)];

            if (current.AddressOutage is { } outage)
                first.Add(new Notification.UnscheduledOutage(outage, now));

            return first;
        }

        var changes = SnapshotDiff.Compare(previous, current);
        var outageChange = changes.OfType<AddressOutageChanged>().SingleOrDefault();
        var scheduleChanges = changes.Where(change => change is not AddressOutageChanged).ToList();
        List<Notification> notifications = [];

        if (changes.Any(change => change is QueueAdded or QueueRemoved))
            notifications.Add(new Notification.QueuesChanged(QueuesOf(previous), QueuesOf(current), now));

        if (outageChange is not null)
            notifications.Add(OutageNotification(outageChange, now));

        if (scheduleChanges.Count > 0)
            notifications.Add(new Notification.ScheduleChanged(current, scheduleChanges, now));

        return notifications;
    }

    private static Notification OutageNotification(AddressOutageChanged change, DateTimeOffset now) => change.Current is { } outage
        ? new Notification.UnscheduledOutage(outage, now)
        : new Notification.UnscheduledOutageEnded(now);

    private static List<QueueId> QueuesOf(Snapshot snapshot) => [.. snapshot.Queues.Select(queue => queue.Queue)];

    // a reason is a code without personal data
    private static string Describe(SourceResult result) => result switch
    {
        SourceResult.Failed failed => $"Failed ({failed.Reason})",
        SourceResult.Unavailable unavailable => $"Unavailable ({unavailable.Reason})",
        _ => result.GetType().Name,
    };
}
