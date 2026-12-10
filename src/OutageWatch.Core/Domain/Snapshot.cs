namespace OutageWatch.Core.Domain;

/// <summary>Snapshot is the state seen at one check; a null Tomorrow means it is not published yet.</summary>
/// <exception cref="ArgumentException">Tomorrow is not the day after Today.</exception>
public sealed record Snapshot(
    QueueId Queue,
    DaySchedule Today,
    DaySchedule? Tomorrow,
    AddressOutage? AddressOutage,
    DateTime UpdatedAt)
{
    public DaySchedule? Tomorrow { get; } = Tomorrow is null || Tomorrow.Date == Today.Date.AddDays(1)
        ? Tomorrow
        : throw new ArgumentException(
            $"Tomorrow must be the day after today ({Today.Date.AddDays(1):O}), but it is {Tomorrow.Date:O}.",
            nameof(Tomorrow));
}
