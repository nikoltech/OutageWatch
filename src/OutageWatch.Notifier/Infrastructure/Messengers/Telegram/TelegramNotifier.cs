using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Notifier.Infrastructure.Messengers.WhatsApp;
using OutageWatch.Notifier.Infrastructure.Resilience;
using OutageWatch.Notifier.Infrastructure.Schedule;
using Polly;
using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Registry;
using Polly.Timeout;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace OutageWatch.Notifier.Infrastructure.Messengers.Telegram;

/// <summary>TelegramNotifier sends a notification to the owner's chat; the schedule messages carry a button to forward them to WhatsApp.</summary>
internal sealed class TelegramNotifier(
    IHttpClientFactory httpClients,
    IOptions<TelegramOptions> telegram,
    IOptions<ScheduleOptions> schedule,
    ResiliencePipelineProvider<string> pipelines,
    ILogger<TelegramNotifier> logger) : INotifier
{
    public const string PipelineName = "telegram-send";
    public const string HttpClientName = "telegram";

    private const string WhatsAppButtonText = "В WhatsApp";
    private const string WhatsAppShareUrl = "https://wa.me/?text=";
    private const int TooManyRequests = 429;
    private const int FirstServerError = 500;

    // the client's own 429 retry waits on the system clock inside one attempt; the pipeline owns retries
    private readonly TelegramBotClient _bot = new(
        new TelegramBotClientOptions(telegram.Value.BotToken!) { RetryThreshold = 0 },
        httpClients.CreateClient(HttpClientName));
    private readonly TimeZoneInfo _zone = TimeZoneInfo.FindSystemTimeZoneById(schedule.Value.TimeZone!);

    public async Task<bool> SendAsync(Notification notification, CancellationToken ct)
    {
        var kind = notification.GetType().Name;
        var text = MessageTextBuilder.Build(notification, _zone);
        var html = TelegramFormatter.Format(text);
        var button = notification is Notification.CurrentSchedule or Notification.ScheduleChanged ? WhatsAppButton(text) : null;

        try
        {
            await pipelines.GetPipeline(PipelineName).ExecuteAsync(
                async token => await _bot.SendMessage(telegram.Value.ChatId!, html, ParseMode.Html, replyMarkup: button, cancellationToken: token),
                ct);
        }
        catch (Exception ex) when (IsExpectedFailure(ex))
        {
            // the type only: the message may quote the request URL with the token
            logger.LogWarning("Telegram: {Notification} not sent: {ExceptionType}", kind, ex.GetType().Name);
            return false;
        }

        logger.LogInformation("Telegram: {Notification} sent", kind);
        return true;
    }

    public static void ConfigurePipeline(ResiliencePipelineBuilder builder, ResilienceOptions options, TimeProvider time)
    {
        builder.AddAdapterResilience(options, time, ex => IsRetryable(ex, options.AttemptTimeout), RetryAfterOf);

        // the telemetry would log exception messages, which may quote the request URL with the token
        builder.TelemetryListener = null;
    }

    private static InlineKeyboardMarkup WhatsAppButton(StyledText text) =>
        new(InlineKeyboardButton.WithUrl(WhatsAppButtonText, WhatsAppShareUrl + Uri.EscapeDataString(WhatsAppFormatter.Format(text))));

    private static bool IsRetryable(Exception ex, TimeSpan attemptTimeout) => ex switch
    {
        TimeoutRejectedException => true,
        ApiRequestException { ErrorCode: TooManyRequests } api => RetryAfterOf(api) is not { } wait || wait <= attemptTimeout,
        ApiRequestException api => api.ErrorCode >= FirstServerError,
        RequestException => true,
        _ => false,
    };

    // after the retries (or without them) these are expected failures; any other Bot API answer means a wrong token, chat or markup
    private static bool IsExpectedFailure(Exception ex) => ex switch
    {
        TimeoutRejectedException or BrokenCircuitException or RateLimiterRejectedException => true,
        ApiRequestException api => api.ErrorCode is TooManyRequests or >= FirstServerError,
        RequestException => true,
        _ => false,
    };

    private static TimeSpan? RetryAfterOf(Exception ex) =>
        ex is ApiRequestException { ErrorCode: TooManyRequests, Parameters.RetryAfter: { } seconds }
            ? TimeSpan.FromSeconds(seconds)
            : null;
}
