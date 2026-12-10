using OutageWatch.Notifier.Infrastructure;
using Polly;
using Polly.CircuitBreaker;
using Polly.RateLimiting;

namespace OutageWatch.Tests.Infrastructure;

public class AdapterResilienceTests
{
    private const int Attempts = 3;
    private const string Result = "ok";

    [Fact]
    public async Task AddAdapterResilience_TransientFailureBeforeLastAttempt_ReturnsResult()
    {
        var pipeline = CreatePipeline();
        var calls = 0;

        var result = await pipeline.ExecuteAsync(async _ =>
        {
            await Task.Yield();
            if (++calls < Attempts)
                throw new HttpRequestException();

            return Result;
        }, TestContext.Current.CancellationToken);

        Assert.Equal(Result, result);
        Assert.Equal(Attempts, calls);
    }

    [Fact]
    public async Task AddAdapterResilience_AlwaysFailing_GivesUpAfterThreeAttempts()
    {
        var pipeline = CreatePipeline();
        var calls = 0;

        await Assert.ThrowsAsync<HttpRequestException>(async () => await pipeline.ExecuteAsync(async _ =>
        {
            await Task.Yield();
            calls++;
            throw new HttpRequestException();
        }, TestContext.Current.CancellationToken));

        Assert.Equal(Attempts, calls);
    }

    [Fact]
    public async Task AddAdapterResilience_FailureNotMarkedRetryable_IsNotRetried()
    {
        var pipeline = new ResiliencePipelineBuilder()
            .AddAdapterResilience(OptionsOf(), ex => ex is HttpRequestException)
            .Build();
        var calls = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await pipeline.ExecuteAsync(async _ =>
        {
            await Task.Yield();
            calls++;
            throw new InvalidOperationException();
        }, TestContext.Current.CancellationToken));

        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task AddAdapterResilience_FailuresInARow_OpenCircuitUntilRunEnds()
    {
        var pipeline = CreatePipeline(OptionsOf(attempts: 1, breakerFailures: 3));
        var calls = 0;

        for (var call = 0; call < 3; call++)
            await Assert.ThrowsAsync<HttpRequestException>(async () => await Fail(pipeline, () => calls++));

        await Assert.ThrowsAsync<BrokenCircuitException>(async () => await Fail(pipeline, () => calls++));
        Assert.Equal(3, calls);
    }

    [Fact]
    public async Task AddAdapterResilience_SuccessBetweenFailures_KeepsCircuitClosed()
    {
        var pipeline = CreatePipeline(OptionsOf(attempts: 1, breakerFailures: 3));

        await Assert.ThrowsAsync<HttpRequestException>(async () => await Fail(pipeline, () => { }));
        await Assert.ThrowsAsync<HttpRequestException>(async () => await Fail(pipeline, () => { }));
        await pipeline.ExecuteAsync(_ => ValueTask.FromResult(Result), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<HttpRequestException>(async () => await Fail(pipeline, () => { }));
    }

    [Fact]
    public async Task AddAdapterResilience_MoreAttemptsThanLimit_RejectsTheExcess()
    {
        var pipeline = CreatePipeline(OptionsOf(attempts: 1, maxRequests: 2));
        var calls = 0;

        for (var call = 0; call < 2; call++)
            await pipeline.ExecuteAsync(_ => ValueTask.FromResult(++calls), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<RateLimiterRejectedException>(
            async () => await pipeline.ExecuteAsync(_ => ValueTask.FromResult(++calls), TestContext.Current.CancellationToken));
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task AddAdapterResilience_RetriesCountAgainstTheLimit()
    {
        var pipeline = CreatePipeline(OptionsOf(attempts: 3, maxRequests: 2));
        var calls = 0;

        await Assert.ThrowsAsync<RateLimiterRejectedException>(async () => await Fail(pipeline, () => calls++));

        Assert.Equal(2, calls);
    }

    private static async ValueTask Fail(ResiliencePipeline pipeline, Action onCall) =>
        await pipeline.ExecuteAsync(async _ =>
        {
            await Task.Yield();
            onCall();
            throw new HttpRequestException();
        }, TestContext.Current.CancellationToken);

    private static ResilienceOptions OptionsOf(int attempts = Attempts, int breakerFailures = 3, int maxRequests = 10) => new()
    {
        Attempts = attempts,
        RetryDelay = TimeSpan.Zero,
        BreakerFailures = breakerFailures,
        MaxRequestsPerRun = maxRequests,
    };

    private static ResiliencePipeline CreatePipeline(ResilienceOptions? options = null) =>
        new ResiliencePipelineBuilder().AddAdapterResilience(options ?? OptionsOf()).Build();
}
