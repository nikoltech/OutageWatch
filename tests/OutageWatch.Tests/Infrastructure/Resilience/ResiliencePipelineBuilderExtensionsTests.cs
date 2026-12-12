using OutageWatch.Notifier.Infrastructure.Resilience;
using OutageWatch.Tests.TestSupport;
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
    private static readonly TimeSpan UnreachableTimeout = TimeSpan.FromDays(1);
    private static readonly TimeSpan Moment = TimeSpan.FromSeconds(1);

    private readonly TimerAwareTimeProvider _time = new();

    [Fact]
    public async Task AddAdapterResilience_TransientFailureBeforeLastAttempt_ReturnsResult()
    {
        var pipeline = CreatePipeline();
        var calls = 0;

        var result = await pipeline.ExecuteAsync(
            _ => ++calls < Attempts ? ValueTask.FromException<string>(new HttpRequestException()) : ValueTask.FromResult(Result),
            TestContext.Current.CancellationToken);

        Assert.Equal(Result, result);
        Assert.Equal(Attempts, calls);
    }

    [Fact]
    public async Task AddAdapterResilience_RetryDelayGiven_WaitsBeforeTheNextAttempt()
    {
        var pipeline = CreatePipeline(OptionsOf(attempts: 2, retryDelay: RetryDelay));
        var calls = 0;

        var executing = pipeline.ExecuteAsync(
            _ => ++calls < 2 ? ValueTask.FromException<string>(new HttpRequestException()) : ValueTask.FromResult(Result),
            TestContext.Current.CancellationToken).AsTask();
        var retryWait = await _time.NextTimerAsync(dueTime => dueTime < UnreachableTimeout, TestContext.Current.CancellationToken);
        var callsBeforeTheWaitEnds = calls;
        _time.Advance(retryWait);
        var result = await executing;

        Assert.True(retryWait > TimeSpan.Zero, "The retry must wait on the injected clock.");
        Assert.Equal(1, callsBeforeTheWaitEnds);
        Assert.Equal(Result, result);
    }

    [Fact]
    public async Task AddAdapterResilience_RetryAfterGiven_WaitsThatLongBeforeTheNextAttempt()
    {
        var pipeline = CreatePipeline(OptionsOf(attempts: 2), retryAfter: _ => ServerDelay);
        var calls = 0;

        var executing = pipeline.ExecuteAsync(
            _ => ++calls < 2 ? ValueTask.FromException<string>(new HttpRequestException()) : ValueTask.FromResult(Result),
            TestContext.Current.CancellationToken).AsTask();
        var retryWait = await _time.NextTimerAsync(dueTime => dueTime < UnreachableTimeout, TestContext.Current.CancellationToken);
        var callsBeforeTheWaitEnds = calls;
        _time.Advance(retryWait);
        var result = await executing;

        Assert.Equal(ServerDelay, retryWait);
        Assert.Equal(1, callsBeforeTheWaitEnds);
        Assert.Equal(Result, result);
    }

    [Fact]
    public async Task AddAdapterResilience_AlwaysFailing_GivesUpAfterThreeAttempts()
    {
        var pipeline = CreatePipeline();
        var calls = 0;

        await Assert.ThrowsAsync<HttpRequestException>(() => Fail(pipeline, () => calls++));

        Assert.Equal(Attempts, calls);
    }

    [Fact]
    public async Task AddAdapterResilience_FailureNotMarkedRetryable_IsNotRetried()
    {
        var pipeline = CreatePipeline(shouldRetry: ex => ex is HttpRequestException);
        var calls = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await pipeline.ExecuteAsync(_ =>
        {
            calls++;
            return ValueTask.FromException(new InvalidOperationException());
        }, TestContext.Current.CancellationToken));

        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task AddAdapterResilience_AttemptExceedsTimeout_ThrowsOnceTheClockPassesIt()
    {
        var pipeline = CreatePipeline(OptionsOf(attempts: 1, attemptTimeout: AttemptTimeout));

        var executing = pipeline.ExecuteAsync(
            async ct => await Task.Delay(Timeout.InfiniteTimeSpan, _time, ct),
            TestContext.Current.CancellationToken).AsTask();
        _time.Advance(AttemptTimeout - Moment);
        var completedBeforeTheTimeout = executing.IsCompleted;
        _time.Advance(Moment);

        Assert.False(completedBeforeTheTimeout);
        await Assert.ThrowsAsync<TimeoutRejectedException>(() => executing);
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

        await Assert.ThrowsAsync<RateLimiterRejectedException>(() => Fail(pipeline, () => calls++));

        Assert.Equal(2, calls);
    }

    private static async Task Fail(ResiliencePipeline pipeline, Action onCall) =>
        await pipeline.ExecuteAsync(_ =>
        {
            onCall();
            return ValueTask.FromException(new HttpRequestException());
        }, TestContext.Current.CancellationToken);

    private static ResilienceOptions OptionsOf(
        int attempts = Attempts,
        int breakerFailures = 3,
        int maxRequests = 10,
        TimeSpan? retryDelay = null,
        TimeSpan? attemptTimeout = null) => new()
    {
        Attempts = attempts,
        RetryDelay = retryDelay ?? TimeSpan.Zero,
        AttemptTimeout = attemptTimeout ?? UnreachableTimeout,
        BreakerFailures = breakerFailures,
        MaxRequestsPerRun = maxRequests,
    };

    private ResiliencePipeline CreatePipeline(ResilienceOptions? options = null, Predicate<Exception>? shouldRetry = null,
        Func<Exception, TimeSpan?>? retryAfter = null) =>
        new ResiliencePipelineBuilder().AddAdapterResilience(options ?? OptionsOf(), _time, shouldRetry, retryAfter).Build();
}
