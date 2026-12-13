using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Configuration;
using OutageWatch.Notifier.Infrastructure.Dtek.Browser;
using OutageWatch.Notifier.Infrastructure.Resilience;

namespace OutageWatch.Notifier.Infrastructure.Dtek;

public static class DependencyInjection
{
    public static IServiceCollection AddDtek(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<DtekOptions, DtekOptionsValidator>(config, DtekOptions.SectionName);
        services.AddAdapterPipeline<DtekOptions>(
            ScheduleSource.PipelineName,
            options => options.Resilience,
            (ex, _) => ScheduleSource.IsTransient(ex));
        services.AddSingleton<IPageSetup, SkipHeavyResources>();
        services.AddSingleton<IScheduleSource, ScheduleSource>();
        return services;
    }
}
