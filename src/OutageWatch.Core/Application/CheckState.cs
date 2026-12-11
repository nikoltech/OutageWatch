using OutageWatch.Core.Domain;

namespace OutageWatch.Core.Application;

/// <summary>CheckState is what one run leaves for the next: the last announced snapshot and the source failure streak.</summary>
/// <param name="LastSnapshot">The snapshot last announced; null before the first one.</param>
/// <param name="FailingSince">When the current failure streak began; null while the source works.</param>
/// <param name="Alerted">Whether the streak has been announced.</param>
/// <exception cref="ArgumentException"><paramref name="Alerted"/> is set without <paramref name="FailingSince"/>.</exception>
public sealed record CheckState(Snapshot? LastSnapshot, DateTimeOffset? FailingSince, bool Alerted)
{
    public bool Alerted { get; } = !Alerted || FailingSince is not null
        ? Alerted
        : throw new ArgumentException("A state can be alerted only while the source is failing.", nameof(Alerted));
}
