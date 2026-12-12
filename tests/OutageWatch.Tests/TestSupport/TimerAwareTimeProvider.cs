using Microsoft.Extensions.Time.Testing;

namespace OutageWatch.Tests.TestSupport;

internal sealed class TimerAwareTimeProvider : FakeTimeProvider
{
    private readonly List<TimeSpan> _started = [];
    private readonly List<(TimeSpan DueTime, TaskCompletionSource Started)> _waiters = [];

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);

        lock (_started)
        {
            _started.Add(dueTime);
            foreach (var waiter in _waiters.Where(waiter => waiter.DueTime == dueTime))
                waiter.Started.TrySetResult();
            _waiters.RemoveAll(waiter => waiter.DueTime == dueTime);
        }

        return timer;
    }

    public Task WaitForTimerAsync(TimeSpan dueTime, CancellationToken ct)
    {
        lock (_started)
        {
            if (_started.Contains(dueTime))
                return Task.CompletedTask;

            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiters.Add((dueTime, started));
            return started.Task.WaitAsync(ct);
        }
    }
}
