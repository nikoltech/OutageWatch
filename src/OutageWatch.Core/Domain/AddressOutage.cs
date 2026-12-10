namespace OutageWatch.Core.Domain;

/// <summary>AddressOutage is an outage at the watched address; the strings are kept as DTEK gives them.</summary>
public sealed record AddressOutage(string Type, string Reason, DateTime Start, DateTime? End);
