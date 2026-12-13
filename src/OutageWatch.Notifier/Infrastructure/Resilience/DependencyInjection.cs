using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OutageWatch.Notifier.Configuration;
using Polly;

namespace OutageWatch.Notifier.Infrastructure.Resilience;

public static class DependencyInjection
{
    /// <summary>AddAdapterPipeline registers the named pipeline of one adapter operation together with the shared Resilience options it reads.</summary>
    public static IServiceCollection AddAdapterPipeline(this IServiceCollection services,
        IConfiguration config,
        string name,
        Func<Exception, ResilienceOptions, bool> shouldRetry,
        Func<Exception, TimeSpan?>? retryAfter = null)
    {
        services.AddValidatedOptions<ResilienceOptions, ResilienceOptionsValidator>(config, ResilienceOptions.SectionName);
        services.AddResiliencePipeline(
            name,
            (builder, context) =>
            {
                var options = context.ServiceProvider.GetRequiredService<IOptions<ResilienceOptions>>().Value;
                var time = context.ServiceProvider.GetRequiredService<TimeProvider>();
                builder.AddAdapterResilience(options, time, ex => shouldRetry(ex, options), retryAfter);

                // the telemetry would log attempt results and exception messages, which may quote the address or a request URL with the token
                builder.TelemetryListener = null;
            });
        return services;
    }
}
