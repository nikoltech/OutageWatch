using OutageWatch.Core.Domain;

namespace OutageWatch.Core.Application;

/// <summary>SourceResult is the outcome of one read: a snapshot or the reason there is none.</summary>
public abstract record SourceResult
{
    private SourceResult()
    {
    }

    public sealed record Ok(Snapshot Snapshot) : SourceResult;

    /// <summary>Blocked means the WAF stopped the request.</summary>
    public sealed record Blocked : SourceResult;

    /// <summary>ScheduleMissing means the page came without a schedule.</summary>
    public sealed record ScheduleMissing : SourceResult;

    /// <summary>Unavailable is a temporary failure; the reason is a code that holds no address, house or queue.</summary>
    public sealed record Unavailable(string Reason) : SourceResult;

    /// <summary>Failed is a permanent failure; the reason is a code that holds no address, house or queue.</summary>
    public sealed record Failed(string Reason) : SourceResult;
}
