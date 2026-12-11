using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Configuration;
using OutageWatch.Notifier.Infrastructure.Dtek.Browser;
using OutageWatch.Notifier.Infrastructure.Resilience;
using Polly;

namespace OutageWatch.Notifier.Infrastructure.Dtek;

public static class DependencyInjection
{
    public static IServiceCollection AddDtek(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<DtekOptions>(config, DtekOptions.SectionName);
        services.AddSingleton<IValidateOptions<DtekOptions>, DtekOptionsValidator>();
        services.AddResilienceOptions(config);
        services.AddValidatedOptions<ScheduleOptions>(config, ScheduleOptions.SectionName);
        services.AddSingleton<IValidateOptions<ScheduleOptions>, ScheduleOptionsValidator>();
        services.AddResiliencePipeline(
            ScheduleSource.PipelineName,
            (builder, context) =>
            {
                var options = context.ServiceProvider.GetRequiredService<IOptions<ResilienceOptions>>().Value;
                var time = context.ServiceProvider.GetRequiredService<TimeProvider>();
                builder.AddAdapterResilience(options, time, ScheduleSource.IsTransient);

                // the telemetry would log attempt results and exception messages, which may quote the address
                builder.TelemetryListener = null;
            });
        services.AddSingleton<IPageSetup, SkipHeavyResources>();
        services.AddSingleton<IScheduleSource, ScheduleSource>();
        return services;
    }
}
