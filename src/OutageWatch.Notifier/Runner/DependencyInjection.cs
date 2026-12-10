using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OutageWatch.Notifier.Configuration;

namespace OutageWatch.Notifier.Runner;

public static class DependencyInjection
{
    public static IServiceCollection AddRunner(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<RunOptions>(config, RunOptions.SectionName);
        services.AddSingleton<IValidateOptions<RunOptions>, RunOptionsValidator>();
        services.AddScoped<CheckRunner>();
        return services;
    }
}
