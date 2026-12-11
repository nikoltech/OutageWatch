using Microsoft.Extensions.Time.Testing;
using OutageWatch.Notifier.Infrastructure.Resilience;
using Polly;
using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Timeout;

namespace OutageWatch.Tests.Infrastructure.Resilience;

public class ResiliencePipelineBuilderExtensionsTests
{
    private const int Attempts = 3;
    private const string Result = "ok";
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ServerDelay = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(30);

    // RunAsync advances the fake clock once per thread turn, so how far it gets depends on the scheduler;
    // only the timeout test wants the attempt timeout to be reachable
    private static readonly TimeSpan UnreachableTimeout = TimeSpan.FromDays(1);
    private static readonly TimeSpan HangDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ClockStep = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider _time = new();

    [Fact]
    public async Task AddAdapterResilience_TransientFailureBeforeLastAttempt_ReturnsResult()
    {
        var pipeline = CreatePipeline();
        var calls = 0;
        var start = _time.GetUtcNow();

        var result = await RunAsync(pipeline.ExecuteAsync(async _ =>
        {
            await Task.Yield();
            if (++calls < Attempts)
                throw new HttpRequestException();

            return Result;
        }, TestContext.Current.CancellationToken).AsTask());

        Assert.Equal(Result, result);
        Assert.Equal(Attempts, calls);
        Assert.True(_time.GetUtcNow() > start, "The retry delay must run on the injected clock.");
    }

    [Fact]
    public async Task AddAdapterResilience_RetryAfterGiven_WaitsExactlyThatLong()
    {
        var pipeline = CreatePipeline(OptionsOf(attempts: 2), retryAfter: _ => ServerDelay);
        var calls = 0;

        var task = pipeline.ExecuteAsync(async _ =>
        {
            await Task.Yield();
            if (++calls < 2)
                throw new HttpRequestException();

            return Result;
        }, TestContext.Current.CancellationToken).AsTask();
        await SettleAsync();
        _time.Advance(ServerDelay - ClockStep);
        await SettleAsync();

        Assert.False(task.IsCompleted, "The retry must wait for the whole delay the server asked for.");

        _time.Advance(ClockStep);
        Assert.Equal(Result, await task);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task AddAdapterResilience_AlwaysFailing_GivesUpAfterThreeAttempts()
    {
        var pipeline = CreatePipeline();
        var calls = 0;

        await Assert.ThrowsAsync<HttpRequestException>(() => RunAsync(Fail(pipeline, () => calls++)));

        Assert.Equal(Attempts, calls);
    }

    [Fact]
    public async Task AddAdapterResilience_FailureNotMarkedRetryable_IsNotRetried()
    {
        var pipeline = CreatePipeline(shouldRetry: ex => ex is HttpRequestException);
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
    public async Task AddAdapterResilience_AttemptExceedsTimeout_ThrowsOnceTheClockPassesIt()
    {
        var pipeline = CreatePipeline(OptionsOf(attempts: 1, attemptTimeout: AttemptTimeout));
        var start = _time.GetUtcNow();

        await Assert.ThrowsAsync<TimeoutRejectedException>(() => RunAsync(pipeline.ExecuteAsync(
            async ct => await Task.Delay(HangDuration, _time, ct),
            TestContext.Current.CancellationToken).AsTask()));

        Assert.True(_time.GetUtcNow() - start >= AttemptTimeout, "The timeout must run on the injected clock.");
    }

    [Fact]
    public async Task AddAdapterResilience_FailuresInARow_OpenCircuitUntilRunEnds()
    {
        var pipeline = CreatePipeline(OptionsOf(attempts: 1, breakerFailures: 3));
        var calls = 0;

        for (var call = 0; call < 3; call++)
            await Assert.ThrowsAsync<HttpRequestException>(() => Fail(pipeline, () => calls++));

        await Assert.ThrowsAsync<BrokenCircuitException>(() => Fail(pipeline, () => calls++));
        Assert.Equal(3, calls);
    }

    [Fact]
    public async Task AddAdapterResilience_SuccessBetweenFailures_KeepsCircuitClosed()
    {
        var pipeline = CreatePipeline(OptionsOf(attempts: 1, breakerFailures: 3));

        await Assert.ThrowsAsync<HttpRequestException>(() => Fail(pipeline, () => { }));
        await Assert.ThrowsAsync<HttpRequestException>(() => Fail(pipeline, () => { }));
        await pipeline.ExecuteAsync(_ => ValueTask.FromResult(Result), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<HttpRequestException>(() => Fail(pipeline, () => { }));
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
        var pipeline = CreatePipeline(OptionsOf(maxRequests: 2));
        var calls = 0;

        await Assert.ThrowsAsync<RateLimiterRejectedException>(() => RunAsync(Fail(pipeline, () => calls++)));

        Assert.Equal(2, calls);
    }

    private static async Task SettleAsync()
    {
        for (var turn = 0; turn < 100; turn++)
            await Task.Yield();
    }

    // advances the fake clock until the task completes, so a delay or timeout never waits for real time
    private async Task RunAsync(Task task)
    {
        while (!task.IsCompleted)
        {
            _time.Advance(ClockStep);
            await Task.Yield();
        }

        await task;
    }

    private async Task<T> RunAsync<T>(Task<T> task)
    {
        await RunAsync((Task)task);
        return await task;
    }

    private static async Task Fail(ResiliencePipeline pipeline, Action onCall) =>
        await pipeline.ExecuteAsync(async _ =>
        {
            await Task.Yield();
            onCall();
            throw new HttpRequestException();
        }, TestContext.Current.CancellationToken);

    private static ResilienceOptions OptionsOf(
        int attempts = Attempts,
        int breakerFailures = 3,
        int maxRequests = 10,
        TimeSpan? attemptTimeout = null) => new()
    {
        Attempts = attempts,
        RetryDelay = RetryDelay,
        AttemptTimeout = attemptTimeout ?? UnreachableTimeout,
        BreakerFailures = breakerFailures,
        MaxRequestsPerRun = maxRequests,
        BlockedPause = TimeSpan.FromMinutes(30),
    };

    private ResiliencePipeline CreatePipeline(ResilienceOptions? options = null, Predicate<Exception>? shouldRetry = null,
        Func<Exception, TimeSpan?>? retryAfter = null) =>
        new ResiliencePipelineBuilder().AddAdapterResilience(options ?? OptionsOf(), _time, shouldRetry, retryAfter).Build();
}
