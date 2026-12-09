using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier;

namespace OutageWatch.Tests;

public class NotifierHostTests
{
    [Fact]
    public void Build_RegistersCheckScheduleAndRunner()
    {
        using var host = NotifierHost.Build([]);

        Assert.NotNull(host.Services.GetRequiredService<ICheckSchedule>());
        Assert.NotNull(host.Services.GetRequiredService<CheckRunner>());
    }

    [Fact]
    public void Build_LoadsRunTimeoutFromAppsettings()
    {
        using var host = NotifierHost.Build([]);

        var options = host.Services.GetRequiredService<IOptions<RunOptions>>().Value;

        Assert.Equal(TimeSpan.FromMinutes(5), options.Timeout);
    }

    [Fact]
    public async Task RunAsync_RunsCheckOnce()
    {
        var check = new FakeCheck();
        var runner = CreateRunner(check, TimeSpan.FromMinutes(5));

        await runner.RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, check.Runs);
    }

    [Fact]
    public async Task RunAsync_CancelsCheckAfterTimeoutWithoutThrowing()
    {
        var check = new FakeCheck { Hang = true };
        var runner = CreateRunner(check, TimeSpan.FromMilliseconds(50));

        await runner.RunAsync(TestContext.Current.CancellationToken);

        Assert.True(check.WasCancelled);
    }

    [Fact]
    public async Task RunAsync_PropagatesCancellationFromCaller()
    {
        var check = new FakeCheck { Hang = true };
        var runner = CreateRunner(check, TimeSpan.FromMinutes(5));
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cts.CancelAfter(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => runner.RunAsync(cts.Token));
    }

    [Fact]
    public async Task RunAsync_PropagatesCheckFailure()
    {
        var runner = CreateRunner(new FakeCheck { Fail = true }, TimeSpan.FromMinutes(5));

        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync(TestContext.Current.CancellationToken));
    }

    private static CheckRunner CreateRunner(ICheckSchedule check, TimeSpan timeout) =>
        new(check, Options.Create(new RunOptions { Timeout = timeout }), NullLogger<CheckRunner>.Instance);

    private sealed class FakeCheck : ICheckSchedule
    {
        public int Runs { get; private set; }
        public bool Hang { get; init; }
        public bool Fail { get; init; }
        public bool WasCancelled { get; private set; }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            Runs++;
            if (Fail)
            {
                throw new InvalidOperationException();
            }

            if (Hang)
            {
                try
                {
                    await Task.Delay(Timeout.Infinite, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    WasCancelled = true;
                    throw;
                }
            }
        }
    }
}
