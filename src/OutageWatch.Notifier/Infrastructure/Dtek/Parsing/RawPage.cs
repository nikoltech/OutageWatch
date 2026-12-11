namespace OutageWatch.Notifier.Infrastructure.Dtek.Parsing;

/// <summary>RawPage is what the browser read: the page HTML, the fact JSON if the page had it, and the address response.</summary>
internal sealed record RawPage(string Html, string? FactJson, string AddressBody)
{
    // resilience telemetry logs the result of an attempt, and the address response is private
    public override string ToString() => nameof(RawPage);
}
