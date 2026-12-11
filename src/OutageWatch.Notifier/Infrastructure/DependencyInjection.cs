using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OutageWatch.Notifier.Configuration;
using OutageWatch.Notifier.Infrastructure.Dtek;
using OutageWatch.Notifier.Infrastructure.Resilience;
using OutageWatch.Notifier.Infrastructure.State;
using OutageWatch.Notifier.Infrastructure.Telegram;

namespace OutageWatch.Notifier.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services,
        IConfiguration config) => services
        .AddDtek(config)
        .AddTelegram(config)
        .AddState();

    /// <summary>AddResilienceOptions binds the shared Resilience section; it is safe to call from every adapter module.</summary>
    public static IServiceCollection AddResilienceOptions(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<ResilienceOptions>(config, ResilienceOptions.SectionName);
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<ResilienceOptions>, ResilienceOptionsValidator>());
        return services;
    }

    /// <summary>AddScheduleOptions binds the shared Schedule section; it is safe to call from every module.</summary>
    public static IServiceCollection AddScheduleOptions(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<ScheduleOptions>(config, ScheduleOptions.SectionName);
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<ScheduleOptions>, ScheduleOptionsValidator>());
        return services;
    }
}
