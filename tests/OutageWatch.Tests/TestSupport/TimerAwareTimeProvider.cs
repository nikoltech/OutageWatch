using System.Threading.Channels;
using Microsoft.Extensions.Time.Testing;

namespace OutageWatch.Tests.TestSupport;

internal sealed class TimerAwareTimeProvider : FakeTimeProvider
{
    // fails a test whose code never starts the timer instead of hanging the whole run until its time limit
    private static readonly TimeSpan NoTimerLimit = TimeSpan.FromSeconds(5);

    private readonly Channel<TimeSpan> _armed = Channel.CreateUnbounded<TimeSpan>();

    // a timer may be created disarmed and armed later through Change, so both report: tests need not know how a library uses timers
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ReportingTimer(base.CreateTimer(callback, state, dueTime, period), Report);
        Report(dueTime);
        return timer;
    }

    public async Task<TimeSpan> NextTimerAsync(Func<TimeSpan, bool> match, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(NoTimerLimit);

        try
        {
            while (true)
            {
                var dueTime = await _armed.Reader.ReadAsync(limit.Token);
                if (match(dueTime))
                    return dueTime;
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException($"No matching timer was started within {NoTimerLimit}.");
        }
    }

    private void Report(TimeSpan dueTime)
    {
        if (dueTime != Timeout.InfiniteTimeSpan)
            _armed.Writer.TryWrite(dueTime);
    }

    private sealed class ReportingTimer(ITimer inner, Action<TimeSpan> report) : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            var changed = inner.Change(dueTime, period);
            if (changed)
                report(dueTime);

            return changed;
        }

        public void Dispose() => inner.Dispose();

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}
