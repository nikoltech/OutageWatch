using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Infrastructure.Dtek;
using OutageWatch.Notifier.Infrastructure.Dtek.Browser;
using OutageWatch.Notifier.Infrastructure.Resilience;
using OutageWatch.Notifier.Infrastructure.Schedule;
using Polly;
using Polly.Registry;
using Polly.Simmy;

namespace OutageWatch.Tests.Infrastructure.Dtek;

public class ScheduleSourceTests
{
    private const int Attempts = 3;
    private const int BreakerFailures = 3;
    private static readonly TimeSpan UnreachableTimeout = TimeSpan.FromDays(1);

    private readonly FakeTimeProvider _time = new();
    private int _timeouts;

    [Fact]
    public void IsTransient_TimeoutException_ReturnsTrue() =>
        Assert.True(ScheduleSource.IsTransient(new TimeoutException()));

    [Fact]
    public async Task GetAsync_BrowserAlwaysTimesOut_RetriesThenReturnsBrowserFailed()
    {
        var source = CreateSource(attempts: Attempts);

        var result = await source.GetAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new SourceResult.Unavailable("browser_failed"), result);
        Assert.Equal(Attempts, _timeouts);
    }

    [Fact]
    public async Task GetAsync_TimeoutsInARow_OpenTheCircuit()
    {
        var source = CreateSource(attempts: 1);

        for (var run = 0; run < BreakerFailures; run++)
            await source.GetAsync(TestContext.Current.CancellationToken);
        var result = await source.GetAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new SourceResult.Unavailable("circuit_open"), result);
        Assert.Equal(BreakerFailures, _timeouts);
    }

    // the fault replaces the browser call, so no Chromium is needed: a timeout in LaunchAsync or GotoAsync
    // throws the same System.TimeoutException at this point of the pipeline
    private ScheduleSource CreateSource(int attempts)
    {
        var resilience = new ResilienceOptions
        {
            Attempts = attempts,
            RetryDelay = TimeSpan.Zero,
            AttemptTimeout = UnreachableTimeout,
            BreakerFailures = BreakerFailures,
            MaxRequestsPerRun = 10,
        };
        var pipelines = new ResiliencePipelineRegistry<string>();
        pipelines.TryAddBuilder(ScheduleSource.PipelineName, (builder, _) => builder
            .AddAdapterResilience(resilience, _time, ScheduleSource.IsTransient)
            .AddChaosFault(injectionRate: 1, faultGenerator: () =>
            {
                _timeouts++;
                return new TimeoutException();
            }));

        return new ScheduleSource(
            Options.Create(new DtekOptions()),
            Options.Create(new ScheduleOptions()),
            new SkipHeavyResources(),
            pipelines,
            NullLogger<ScheduleSource>.Instance);
    }
}
