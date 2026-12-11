using Microsoft.Extensions.Logging;
using OutageWatch.Core.Application;

namespace OutageWatch.Notifier.Infrastructure.Telegram;

// a placeholder until the real sender of stage 5: only the kind is logged, the content may hold the private queue
internal sealed class LogNotifier(ILogger<LogNotifier> logger) : INotifier
{
    public Task<bool> SendAsync(Notification notification, CancellationToken ct)
    {
        var kind = notification.GetType().Name;
        logger.LogInformation("Notification: {Notification}", kind);

        return Task.FromResult(true);
    }
}
