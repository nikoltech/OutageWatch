using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Configuration;
using OutageWatch.Notifier.Infrastructure.Resilience;
using OutageWatch.Notifier.Infrastructure.Schedule;
using Polly;

namespace OutageWatch.Notifier.Infrastructure.Messengers.Telegram;

public static class DependencyInjection
{
    public static IServiceCollection AddTelegramNotifier(this IServiceCollection services, IConfiguration config)
    {
        services.AddResilienceOptions(config);
        services.AddValidatedOptions<ScheduleOptions, ScheduleOptionsValidator>(config, ScheduleOptions.SectionName);

        // the token is in the URL path, and the standard logging hides only the query
        services.AddHttpClient(TelegramNotifier.HttpClientName).RemoveAllLoggers();

        services.AddResiliencePipeline(
            TelegramNotifier.PipelineName,
            (builder, context) => TelegramNotifier.ConfigurePipeline(
                builder,
                context.ServiceProvider.GetRequiredService<IOptions<ResilienceOptions>>().Value,
                context.ServiceProvider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<INotifier, TelegramNotifier>();
        return services;
    }
}
