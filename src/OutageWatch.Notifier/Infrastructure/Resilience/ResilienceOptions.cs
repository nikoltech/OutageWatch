namespace OutageWatch.Notifier.Infrastructure.Resilience;

public sealed class ResilienceOptions
{
    public int Attempts { get; set; }

    public TimeSpan RetryDelay { get; set; }

    public TimeSpan AttemptTimeout { get; set; }

    /// <summary>BreakerFailures is the number of failures in a row after which an adapter stops calling until the run ends.</summary>
    public int BreakerFailures { get; set; }

    /// <summary>MaxRequestsPerRun caps the attempts an adapter makes in one run.</summary>
    public int MaxRequestsPerRun { get; set; }
}
