using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;

namespace OutageWatch.Notifier;

public sealed class CheckRunner(ICheckSchedule check, IOptions<RunOptions> options, ILogger<CheckRunner> logger)
{
    /// <summary>RunAsync runs one check; exceeding the run timeout is logged and is not an error.</summary>
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.Timeout);

        try
        {
            await check.RunAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Check cancelled: run timeout exceeded");
        }
    }
}
