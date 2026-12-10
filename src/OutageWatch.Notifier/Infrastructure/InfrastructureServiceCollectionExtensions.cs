using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Notifier.Infrastructure.Dtek;
using OutageWatch.Notifier.Infrastructure.State;
using OutageWatch.Notifier.Infrastructure.Telegram;

namespace OutageWatch.Notifier.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration config) => services
        .AddDtek()
        .AddTelegram(config)
        .AddState();
}
