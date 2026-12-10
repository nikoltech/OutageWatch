namespace OutageWatch.Core.Domain;

/// <summary>HourSlot is the DTEK state of one hour; <c>First</c> and <c>Second</c> mean no power for that half of the hour.</summary>
public enum HourSlot
{
    Yes,
    No,
    First,
    Second,
}
