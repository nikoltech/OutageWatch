using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Notifier.Infrastructure.Dtek;
using OutageWatch.Notifier.Infrastructure.State;
using OutageWatch.Notifier.Infrastructure.Messengers;

namespace OutageWatch.Notifier.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config) =>
        services
            .AddDtek(config)
            .AddMessengers(config)
            .AddState(config);
}
