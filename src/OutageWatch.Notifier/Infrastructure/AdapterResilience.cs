using Polly;
using Polly.Retry;

namespace OutageWatch.Notifier.Infrastructure;

internal static class AdapterResilience
{
    private const int Attempts = 3;
    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan DefaultRetryDelay = TimeSpan.FromSeconds(2);

    public static ResiliencePipelineBuilder AddAdapterResilience(this ResiliencePipelineBuilder builder,
        TimeSpan? retryDelay = null,
        Predicate<Exception>? shouldRetry = null) => builder
        .AddRetry(new RetryStrategyOptions
        {
            MaxRetryAttempts = Attempts - 1,
            Delay = retryDelay ?? DefaultRetryDelay,
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            ShouldHandle = new PredicateBuilder().Handle<Exception>(ex => shouldRetry?.Invoke(ex) ?? true),
        })
        .AddTimeout(AttemptTimeout);
}
