using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Notifier.Configuration;

namespace OutageWatch.Notifier.Runner;

public static class DependencyInjection
{
    public static IServiceCollection AddRunner(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<RunOptions, RunOptionsValidator>(config, RunOptions.SectionName);
        services.AddScoped<CheckRunner>();
        return services;
    }
}
