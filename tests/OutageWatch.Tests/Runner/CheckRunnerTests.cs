using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Runner;

namespace OutageWatch.Tests.Runner;

public class CheckRunnerTests
{
    private static readonly TimeSpan LongTimeout = TimeSpan.FromMinutes(5);

    [Fact]
    public async Task RunAsync_CheckCompletes_RunsCheckOnce()
    {
        var check = new FakeCheck();
        var runner = CreateRunner(check, LongTimeout);

        await runner.RunAsync();

        Assert.Equal(1, check.Runs);
    }

    [Fact]
    public async Task RunAsync_CheckExceedsTimeout_CancelsCheckWithoutThrowing()
    {
        var check = new FakeCheck { Hang = true };
        var time = new FakeTimeProvider();
        var runner = CreateRunner(check, LongTimeout, time);

        var run = runner.RunAsync();
        time.Advance(LongTimeout);
        await run;

        Assert.True(check.WasCancelled);
    }

    [Fact]
    public async Task RunAsync_CheckFails_PropagatesFailure()
    {
        var runner = CreateRunner(new FakeCheck { Fail = true }, LongTimeout);

        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync());
    }

    private static CheckRunner CreateRunner(ICheckSchedule check, TimeSpan timeout, TimeProvider? time = null) =>
        new(check, Options.Create(new RunOptions { Timeout = timeout }), time ?? TimeProvider.System, NullLogger<CheckRunner>.Instance);

    private sealed class FakeCheck : ICheckSchedule
    {
        public int Runs { get; private set; }
        public bool Hang { get; init; }
        public bool Fail { get; init; }
        public bool WasCancelled { get; private set; }

        public async Task RunAsync(CancellationToken ct)
        {
            Runs++;

            if (Fail)
                throw new InvalidOperationException();

            if (Hang)
                await HangUntilCancelledAsync(ct);
        }

        private async Task HangUntilCancelledAsync(CancellationToken ct)
        {
            try
            {
                await Task.Delay(Timeout.Infinite, ct);
            }
            catch (OperationCanceledException)
            {
                WasCancelled = true;
                throw;
            }
        }
    }
}
