using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace OutageWatch.Notifier;

public static class RunServiceCollectionExtensions
{
    public static IServiceCollection AddRun(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<RunOptions>(config, RunOptions.SectionName);
        services.AddSingleton<IValidateOptions<RunOptions>, RunOptionsValidator>();
        services.AddScoped<CheckRunner>();
        return services;
    }
}
