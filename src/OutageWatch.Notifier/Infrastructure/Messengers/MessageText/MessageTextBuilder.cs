using OutageWatch.Core.Application;

namespace OutageWatch.Notifier.Infrastructure.Messengers.MessageText;

/// <summary>MessageTextBuilder words a notification once, for every channel.</summary>
internal static class MessageTextBuilder
{
    public static StyledText Build(Notification notification, TimeZoneInfo zone) => notification switch
    {
        Notification.CurrentSchedule current => ScheduleText.Current(current.Snapshot, current.CheckedAt, zone),
        Notification.ScheduleChanged changed => ScheduleText.Changed(changed.Current, changed.Changes, changed.CheckedAt, zone),
        Notification.UnscheduledOutage outage => new StyledText(
            [new TextBlock(OutageText.Lines(outage.Outage, Moment.Of(outage.CheckedAt, zone)))]),
        Notification.UnscheduledOutageEnded => StyledText.Single("✅ Відключення поза графіком більше не діє. Графік у силі."),
        Notification.QueuesChanged queues => StyledText.Single(
            $"🔀 Змінилися підчерги будинку: було {TextFormat.Queues(queues.Previous)} → стало {TextFormat.Queues(queues.Current)}"),
        Notification.SourceUnavailable unavailable => StyledText.Single(
            $"⚠️ Графік тимчасово недоступний з {TextFormat.Time(TimeZoneInfo.ConvertTime(unavailable.Since, zone).DateTime)}. " +
            "Напишемо, щойно він з'явиться."),
        Notification.SourceRecovered => StyledText.Single("✅ Графік знову доступний"),
        _ => throw new ArgumentOutOfRangeException(nameof(notification), notification, "The notification kind is not known."),
    };
}
