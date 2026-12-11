using System.Threading.RateLimiting;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;

namespace OutageWatch.Notifier.Infrastructure.Resilience;

internal static class ResiliencePipelineBuilderExtensions
{
    // a run lasts minutes: a window and a break this long both mean "until the run ends"
    private static readonly TimeSpan RunLength = TimeSpan.FromHours(1);

    public static ResiliencePipelineBuilder AddAdapterResilience(this ResiliencePipelineBuilder builder,
        ResilienceOptions options,
        TimeProvider timeProvider,
        Predicate<Exception>? shouldRetry = null,
        Func<Exception, TimeSpan?>? retryAfter = null)
    {
        builder.TimeProvider = timeProvider;

        // Polly rejects a retry strategy with no retries, so one attempt means no strategy
        if (options.Attempts > 1)
        {
            builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = options.Attempts - 1,
                Delay = options.RetryDelay,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                DelayGenerator = args => ValueTask.FromResult(
                    args.Outcome.Exception is { } ex ? retryAfter?.Invoke(ex) : null),
                ShouldHandle = new PredicateBuilder().Handle<Exception>(ex => shouldRetry?.Invoke(ex) ?? true),
            });
        }

        return builder
            .AddRateLimiter(new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions
            {
                PermitLimit = options.MaxRequestsPerRun,
                Window = RunLength,
                QueueLimit = 0,
                AutoReplenishment = false,
            }))
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = 1,
                MinimumThroughput = options.BreakerFailures,
                SamplingDuration = RunLength,
                BreakDuration = RunLength,
                ShouldHandle = new PredicateBuilder().Handle<Exception>(ex => shouldRetry?.Invoke(ex) ?? true),
            })
            .AddTimeout(options.AttemptTimeout);
    }
}
