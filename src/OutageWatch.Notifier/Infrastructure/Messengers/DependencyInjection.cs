using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Configuration;
using OutageWatch.Notifier.Infrastructure.Messengers.Telegram;

namespace OutageWatch.Notifier.Infrastructure.Messengers;

public static class DependencyInjection
{
    public static IServiceCollection AddMessengers(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<TelegramOptions>(config, TelegramOptions.SectionName);
        services.AddSingleton<IValidateOptions<TelegramOptions>, TelegramOptionsValidator>();
        services.AddSingleton<INotifier, LogNotifier>();
        return services;
    }
}
