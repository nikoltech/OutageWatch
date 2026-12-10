using Polly;
using Polly.Retry;

namespace OutageWatch.Notifier;

public static class AdapterResilience
{
    private const int Attempts = 3;
    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan DefaultRetryDelay = TimeSpan.FromSeconds(2);

    /// <summary>AddAdapterResilience adds the values shared by adapter pipelines: 3 attempts with jittered backoff, each limited by a timeout.</summary>
    public static ResiliencePipelineBuilder AddAdapterResilience(this ResiliencePipelineBuilder builder, TimeSpan? retryDelay = null) => builder
        .AddRetry(new RetryStrategyOptions
        {
            MaxRetryAttempts = Attempts - 1,
            Delay = retryDelay ?? DefaultRetryDelay,
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
        })
        .AddTimeout(AttemptTimeout);
}
