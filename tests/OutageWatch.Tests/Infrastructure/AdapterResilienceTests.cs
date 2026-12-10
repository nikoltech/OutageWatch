using OutageWatch.Notifier.Infrastructure;
using Polly;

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

    private static ResiliencePipeline CreatePipeline() =>
        new ResiliencePipelineBuilder().AddAdapterResilience(TimeSpan.Zero).Build();
}
