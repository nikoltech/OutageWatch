using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OutageWatch.Notifier.Configuration;

namespace OutageWatch.Notifier.Infrastructure.Resilience;

public static class DependencyInjection
{
    /// <summary>AddResilienceOptions binds the shared Resilience section; it is safe to call from every adapter module.</summary>
    public static IServiceCollection AddResilienceOptions(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<ResilienceOptions>(config, ResilienceOptions.SectionName);
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<ResilienceOptions>, ResilienceOptionsValidator>());
        return services;
    }
}
