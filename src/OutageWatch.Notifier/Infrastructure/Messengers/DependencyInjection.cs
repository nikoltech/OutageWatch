using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Configuration;
using OutageWatch.Notifier.Infrastructure.Messengers.Telegram;

namespace OutageWatch.Notifier.Infrastructure.Messengers;

public static class DependencyInjection
{
    public static IServiceCollection AddMessengers(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<TelegramOptions, TelegramOptionsValidator>(config, TelegramOptions.SectionName);

        if (config.IsEnabled(TelegramOptions.SectionName))
            return services.AddTelegramNotifier(config);

        services.AddSingleton<INotifier, LogNotifier>();
        return services;
    }
}
