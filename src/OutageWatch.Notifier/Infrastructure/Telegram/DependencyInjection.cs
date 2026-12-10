using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OutageWatch.Notifier.Configuration;

namespace OutageWatch.Notifier.Infrastructure.Telegram;

public static class DependencyInjection
{
    public static IServiceCollection AddTelegram(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<TelegramOptions>(config, TelegramOptions.SectionName);
        services.AddSingleton<IValidateOptions<TelegramOptions>, TelegramOptionsValidator>();
        return services;
    }
}
