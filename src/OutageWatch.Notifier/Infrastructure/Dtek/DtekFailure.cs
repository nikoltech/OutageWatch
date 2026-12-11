using OutageWatch.Core.Application;

namespace OutageWatch.Notifier.Infrastructure.Dtek;

/// <summary>DtekFailure declares every failure code of the adapter together with whether it is temporary.</summary>
internal static class DtekFailure
{
    public const string BrowserFailed = "browser_failed";
    public const string CircuitOpen = "circuit_open";
    public const string RateLimited = "rate_limited";
    public const string AddressUnreadable = "address_unreadable";
    public const string AddressRejected = "address_rejected";
    public const string HouseMissing = "house_missing";
    public const string NoQueues = "no_queues";
    public const string QueueInvalid = "queue_invalid";
    public const string QueueMissing = "queue_missing";
    public const string BadHours = "bad_hours";
    public const string BadHourValue = "bad_hour_value";
    public const string TodayMissing = "today_missing";
    public const string FactUnreadable = "fact_unreadable";
    public const string BadDate = "bad_date";

    private static readonly Dictionary<string, FailureKind> Kinds = new()
    {
        [BrowserFailed] = FailureKind.Unavailable,
        [CircuitOpen] = FailureKind.Unavailable,
        [RateLimited] = FailureKind.Unavailable,
        [AddressUnreadable] = FailureKind.Unavailable,
        [AddressRejected] = FailureKind.Unavailable,
        [HouseMissing] = FailureKind.Failed,
        [NoQueues] = FailureKind.Failed,
        [QueueInvalid] = FailureKind.Failed,
        [QueueMissing] = FailureKind.Failed,
        [BadHours] = FailureKind.Failed,
        [BadHourValue] = FailureKind.Failed,
        [TodayMissing] = FailureKind.Failed,
        [FactUnreadable] = FailureKind.Failed,
        [BadDate] = FailureKind.Failed,
    };

    /// <summary>ToResult maps a failure code to <see cref="SourceResult.Unavailable"/> or <see cref="SourceResult.Failed"/>.</summary>
    /// <exception cref="KeyNotFoundException">The code is not declared here.</exception>
    public static SourceResult ToResult(string code) => Kinds[code] switch
    {
        FailureKind.Unavailable => new SourceResult.Unavailable(code),
        _ => new SourceResult.Failed(code),
    };

    private enum FailureKind
    {
        Unavailable,
        Failed,
    }
}
