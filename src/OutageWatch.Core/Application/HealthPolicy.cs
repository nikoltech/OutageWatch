using Microsoft.Extensions.Options;

namespace OutageWatch.Core.Application;

/// <summary>HealthDecision is the failure streak after a check and the notification it calls for, if any.</summary>
internal sealed record HealthDecision(DateTimeOffset? FailingSince, bool Alerted, Notification? Notification);

/// <summary>HealthPolicy decides when a source failure streak is announced and when its end is.</summary>
internal sealed class HealthPolicy(IOptions<HealthOptions> options)
{
    public HealthDecision Decide(DateTimeOffset? failingSince, bool alerted, SourceResult result, DateTimeOffset now)
    {
        if (result is SourceResult.Ok)
            return new(FailingSince: null, Alerted: false, alerted ? new Notification.SourceRecovered(failingSince!.Value, now) : null);

        if (alerted)
            return new(failingSince, Alerted: true, Notification: null);

        var since = failingSince ?? now;

        return ShouldAlert(result, since, now)
            ? new(since, Alerted: true, new Notification.SourceUnavailable(result, since, now))
            : new(since, Alerted: false, Notification: null);
    }

    // a permanent failure will not clear by itself, so it is announced at once
    private bool ShouldAlert(SourceResult result, DateTimeOffset since, DateTimeOffset now) =>
        result is SourceResult.Failed || now - since >= options.Value.AlertAfter;
}
