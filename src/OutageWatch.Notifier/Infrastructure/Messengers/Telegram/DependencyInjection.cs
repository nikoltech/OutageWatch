using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Infrastructure.Resilience;

namespace OutageWatch.Notifier.Infrastructure.Messengers.Telegram;

public static class DependencyInjection
{
    public static IServiceCollection AddTelegramNotifier(this IServiceCollection services)
    {
        // the token is in the URL path, and the standard logging hides only the query
        services.AddHttpClient(TelegramNotifier.HttpClientName).RemoveAllLoggers();

        services.AddAdapterPipeline<TelegramOptions>(
            TelegramNotifier.PipelineName,
            options => options.Resilience,
            (ex, options) => TelegramNotifier.IsRetryable(ex, options.AttemptTimeout),
            TelegramNotifier.RetryAfterOf);
        services.AddSingleton<INotifier, TelegramNotifier>();
        return services;
    }
}
