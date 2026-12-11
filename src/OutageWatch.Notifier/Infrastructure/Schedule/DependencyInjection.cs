using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OutageWatch.Notifier.Configuration;

namespace OutageWatch.Notifier.Infrastructure.Schedule;

public static class DependencyInjection
{
    /// <summary>AddScheduleOptions binds the shared Schedule section; it is safe to call from every adapter module.</summary>
    public static IServiceCollection AddScheduleOptions(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<ScheduleOptions>(config, ScheduleOptions.SectionName);
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<ScheduleOptions>, ScheduleOptionsValidator>());
        return services;
    }
}
