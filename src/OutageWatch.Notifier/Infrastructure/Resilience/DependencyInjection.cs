using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly;

namespace OutageWatch.Notifier.Infrastructure.Resilience;

public static class DependencyInjection
{
    /// <summary>AddAdapterPipeline registers the named pipeline of one adapter operation with the resilience parameters taken from its module's options.</summary>
    public static IServiceCollection AddAdapterPipeline<TOptions>(this IServiceCollection services,
        string name,
        Func<TOptions, ResilienceOptions> resilienceOf,
        Func<Exception, ResilienceOptions, bool> shouldRetry,
        Func<Exception, TimeSpan?>? retryAfter = null)
        where TOptions : class
    {
        services.AddResiliencePipeline(
            name,
            (builder, context) =>
            {
                var options = resilienceOf(context.ServiceProvider.GetRequiredService<IOptions<TOptions>>().Value);
                var time = context.ServiceProvider.GetRequiredService<TimeProvider>();
                builder.AddAdapterResilience(options, time, ex => shouldRetry(ex, options), retryAfter);

                // the telemetry would log attempt results and exception messages, which may quote the address or a request URL with the token
                builder.TelemetryListener = null;
            });
        return services;
    }
}
