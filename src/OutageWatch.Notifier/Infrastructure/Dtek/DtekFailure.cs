using OutageWatch.Core.Application;

namespace OutageWatch.Notifier.Infrastructure.Dtek;

/// <summary>DtekFailure declares every failure code of the adapter and lists the temporary ones; any other code is permanent.</summary>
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

    private static readonly HashSet<string> Temporary = [BrowserFailed, CircuitOpen, RateLimited, AddressUnreadable, AddressRejected];

    /// <summary>ToResult maps a failure code to <see cref="SourceResult.Unavailable"/> or <see cref="SourceResult.Failed"/>.</summary>
    public static SourceResult ToResult(string code) =>
        Temporary.Contains(code) ? new SourceResult.Unavailable(code) : new SourceResult.Failed(code);
}
