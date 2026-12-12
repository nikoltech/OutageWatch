using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;

namespace OutageWatch.Notifier.Infrastructure.State;

// the stored shape of CheckState; Domain stays free of serialization concerns
internal sealed class StateDto
{
    public const int CurrentVersion = 2;

    public required int Version { get; init; }

    public required SnapshotDto? LastSnapshot { get; init; }

    public required DateTimeOffset? FailingSince { get; init; }

    public required bool Alerted { get; init; }

    public required DateTimeOffset? BlockedAt { get; init; }

    public static StateDto From(CheckState state) => new()
    {
        Version = CurrentVersion,
        LastSnapshot = state.LastSnapshot is { } snapshot ? SnapshotDto.From(snapshot) : null,
        FailingSince = state.FailingSince,
        Alerted = state.Alerted,
        BlockedAt = state.BlockedAt,
    };

    public CheckState ToState() => new(LastSnapshot?.ToSnapshot(), FailingSince, Alerted, BlockedAt);
}

internal sealed class SnapshotDto
{
    public required List<QueueDto> Queues { get; init; }

    public required AddressOutageDto? AddressOutage { get; init; }

    public required DateTime UpdatedAt { get; init; }

    public static SnapshotDto From(Snapshot snapshot) => new()
    {
        Queues = [.. snapshot.Queues.Select(QueueDto.From)],
        AddressOutage = snapshot.AddressOutage is { } outage ? AddressOutageDto.From(outage) : null,
        UpdatedAt = snapshot.UpdatedAt,
    };

    // the serializer checks properties for null, not the elements of a list
    public Snapshot ToSnapshot() => new(
        [.. Queues.Select(queue => (queue ?? throw new ArgumentException("A stored queue is null.")).ToQueue())],
        AddressOutage?.ToOutage(),
        UpdatedAt);
}

internal sealed class QueueDto
{
    public required string Queue { get; init; }

    public required DayDto Today { get; init; }

    public required DayDto? Tomorrow { get; init; }

    public static QueueDto From(QueueSchedule queue) => new()
    {
        Queue = queue.Queue.Value,
        Today = DayDto.From(queue.Today),
        Tomorrow = queue.Tomorrow is { } tomorrow ? DayDto.From(tomorrow) : null,
    };

    public QueueSchedule ToQueue() => new(new QueueId(Queue), Today.ToDay(), Tomorrow?.ToDay());
}

internal sealed class DayDto
{
    public required DateOnly Date { get; init; }

    public required List<HourSlot> Hours { get; init; }

    public static DayDto From(DaySchedule day) => new() { Date = day.Date, Hours = [.. day.Hours] };

    public DaySchedule ToDay() => new(Date, Hours);
}

internal sealed class AddressOutageDto
{
    public required string Type { get; init; }

    public required string Reason { get; init; }

    public required DateTime Start { get; init; }

    public required DateTime? End { get; init; }

    public static AddressOutageDto From(AddressOutage outage) => new()
    {
        Type = outage.Type,
        Reason = outage.Reason,
        Start = outage.Start,
        End = outage.End,
    };

    public AddressOutage ToOutage() => new(Type, Reason, Start, End);
}
