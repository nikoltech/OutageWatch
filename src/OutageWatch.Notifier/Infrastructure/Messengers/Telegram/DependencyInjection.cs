using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Configuration;
using OutageWatch.Notifier.Infrastructure.Resilience;
using OutageWatch.Notifier.Infrastructure.Schedule;

namespace OutageWatch.Notifier.Infrastructure.Messengers.Telegram;

public static class DependencyInjection
{
    public static IServiceCollection AddTelegramNotifier(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<ScheduleOptions, ScheduleOptionsValidator>(config, ScheduleOptions.SectionName);

        // the token is in the URL path, and the standard logging hides only the query
        services.AddHttpClient(TelegramNotifier.HttpClientName).RemoveAllLoggers();

        services.AddAdapterPipeline(
            config,
            TelegramNotifier.PipelineName,
            (ex, options) => TelegramNotifier.IsRetryable(ex, options.AttemptTimeout),
            TelegramNotifier.RetryAfterOf);
        services.AddSingleton<INotifier, TelegramNotifier>();
        return services;
    }
}
