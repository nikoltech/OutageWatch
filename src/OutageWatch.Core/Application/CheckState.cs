using OutageWatch.Core.Domain;

namespace OutageWatch.Core.Application;

/// <summary>CheckState is what one run leaves for the next: the last announced snapshot and the source failure streak.</summary>
/// <param name="LastSnapshot">The snapshot last announced; null before the first one.</param>
/// <param name="FailingSince">When the current failure streak began; null while the source works.</param>
/// <param name="Alerted">Whether the streak has been announced.</param>
/// <param name="BlockedAt">When the source last answered Blocked; null after any other result.</param>
/// <exception cref="ArgumentException"><paramref name="Alerted"/> or <paramref name="BlockedAt"/> is set without <paramref name="FailingSince"/>.</exception>
public sealed record CheckState(
    Snapshot? LastSnapshot,
    DateTimeOffset? FailingSince,
    bool Alerted,
    DateTimeOffset? BlockedAt = null)
{
    public bool Alerted { get; } = !Alerted || FailingSince is not null
        ? Alerted
        : throw new ArgumentException("A state can be alerted only while the source is failing.", nameof(Alerted));

    public DateTimeOffset? BlockedAt { get; } = BlockedAt is null || FailingSince is not null
        ? BlockedAt
        : throw new ArgumentException("A state can be blocked only while the source is failing.", nameof(BlockedAt));
}
