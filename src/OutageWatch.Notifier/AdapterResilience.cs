using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Retry;

namespace OutageWatch.Notifier;

public static class AdapterResilience
{
    public const string PipelineName = "adapter";

    private const int Attempts = 3;
    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan DefaultRetryDelay = TimeSpan.FromSeconds(2);

    /// <summary>AddAdapterResilience registers the named pipeline adapters use for transient failures: per-attempt timeout, 3 attempts with jittered backoff.</summary>
    public static IServiceCollection AddAdapterResilience(this IServiceCollection services, TimeSpan? retryDelay = null)
    {
        services.AddResiliencePipeline(PipelineName, builder => builder
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = Attempts - 1,
                Delay = retryDelay ?? DefaultRetryDelay,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
            })
            .AddTimeout(AttemptTimeout));
        return services;
    }
}
