using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;

namespace OutageWatch.Notifier.Runner;

internal sealed class CheckRunner(ICheckSchedule check, IOptions<RunOptions> options, ILogger<CheckRunner> logger)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(options.Value.Timeout);

        try
        {
            await check.RunAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            logger.LogWarning("Check cancelled: run timeout exceeded");
        }
    }
}
