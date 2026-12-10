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
    public async Task RunAsync(CancellationToken ct = default)
    {
        using var deadline = new CancellationTokenSource(options.Value.Timeout, time);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct, deadline.Token);

        try
        {
            await check.RunAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            logger.LogWarning("Check cancelled: run timeout exceeded");
        }
    }
}
