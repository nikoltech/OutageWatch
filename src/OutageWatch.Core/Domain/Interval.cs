namespace OutageWatch.Core.Domain;

/// <summary>Interval is a span of one power state within a day; the end of the day is <c>24:00</c>.</summary>
public sealed record Interval(TimeSpan Start, TimeSpan End, PowerState State)
{
    public TimeSpan Duration => End - Start;
}
