namespace OutageWatch.Core.Domain;

/// <summary>Snapshot is the state seen at one check: the house's sub-queues in DTEK's order.</summary>
/// <exception cref="ArgumentException">
/// There are no queues, a queue repeats, or the queues disagree on today's date or on having tomorrow.
/// </exception>
public sealed record Snapshot(IReadOnlyList<QueueSchedule> Queues, AddressOutage? AddressOutage, DateTime UpdatedAt)
{
    public IReadOnlyList<QueueSchedule> Queues { get; } = Validated(Queues);

    private static IReadOnlyList<QueueSchedule> Validated(IReadOnlyList<QueueSchedule> queues)
    {
        if (queues.Count == 0)
            throw new ArgumentException("A snapshot must have at least one queue.", nameof(queues));

        if (queues.Select(queue => queue.Queue).Distinct().Count() != queues.Count)
            throw new ArgumentException("A snapshot must not repeat a queue.", nameof(queues));

        var first = queues[0];

        if (queues.Any(queue => queue.Today.Date != first.Today.Date || (queue.Tomorrow is null) != (first.Tomorrow is null)))
            throw new ArgumentException(
                "All queues of a snapshot must have the same today and either all or none must have tomorrow.",
                nameof(queues));

        return queues;
    }
}
