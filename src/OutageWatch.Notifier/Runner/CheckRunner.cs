using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;

namespace OutageWatch.Notifier.Runner;

internal sealed class CheckRunner(
    ICheckSchedule check,
    IOptions<RunOptions> options,
    TimeProvider time,
    ILogger<CheckRunner> logger)
{
    public async Task RunAsync()
    {
        using var deadline = new CancellationTokenSource(options.Value.Timeout, time);

        try
        {
            await check.RunAsync(deadline.Token);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            logger.LogWarning("Check cancelled: run timeout exceeded");
        }
    }
}
