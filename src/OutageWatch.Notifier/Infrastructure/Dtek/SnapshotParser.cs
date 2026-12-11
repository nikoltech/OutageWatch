using OutageWatch.Core.Domain;

namespace OutageWatch.Notifier.Infrastructure.Dtek;

/// <summary>RawPage is what the browser read: the page HTML, the fact JSON if the page had it, and the address response.</summary>
internal sealed record RawPage(string Html, string? FactJson, string AddressBody)
{
    // resilience telemetry logs the result of an attempt, and the address response is private
    public override string ToString() => nameof(RawPage);
}

internal static class SnapshotParser
{
    public static Parsed<Snapshot> Parse(RawPage raw, string house, TimeZoneInfo zone)
    {
        if (raw.FactJson is null)
            return WafPage.IsChallenge(raw.Html) ? new Parsed<Snapshot>.Blocked() : new Parsed<Snapshot>.ScheduleMissing();

        switch (AddressParser.Parse(raw.AddressBody, house))
        {
            case Parsed<HouseInfo>.Success { Value: var info }:
                return ParseSchedule(raw.FactJson, info, zone);
            case Parsed<HouseInfo>.Failure failure:
                return new Parsed<Snapshot>.Failure(failure.Reason, failure.RejectedDate);
            case Parsed<HouseInfo>.Blocked:
                return new Parsed<Snapshot>.Blocked();
            default:
                return new Parsed<Snapshot>.ScheduleMissing();
        }
    }

    private static Parsed<Snapshot> ParseSchedule(string factJson, HouseInfo info, TimeZoneInfo zone) =>
        FactParser.Parse(factJson, info.Queues, zone) switch
        {
            Parsed<FactData>.Success { Value: var fact } =>
                new Parsed<Snapshot>.Success(new Snapshot(fact.Queues, info.Outage, fact.UpdatedAt)),
            Parsed<FactData>.Failure failure => new Parsed<Snapshot>.Failure(failure.Reason, failure.RejectedDate),
            _ => new Parsed<Snapshot>.ScheduleMissing(),
        };
}
