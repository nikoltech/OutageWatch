using OutageWatch.Notifier;
using Polly;

namespace OutageWatch.Tests;

public class AdapterResilienceTests
{
    [Fact]
    public async Task Pipeline_RetriesTransientFailureUntilSuccess()
    {
        var pipeline = CreatePipeline();
        var calls = 0;

        var result = await pipeline.ExecuteAsync(async _ =>
        {
            await Task.Yield();
            if (++calls < 3)
            {
                throw new HttpRequestException();
            }

            return "ok";
        }, TestContext.Current.CancellationToken);

        Assert.Equal("ok", result);
        Assert.Equal(3, calls);
    }

    [Fact]
    public async Task Pipeline_GivesUpAfterThreeAttempts()
    {
        var pipeline = CreatePipeline();
        var calls = 0;

        await Assert.ThrowsAsync<HttpRequestException>(async () => await pipeline.ExecuteAsync(async _ =>
        {
            await Task.Yield();
            calls++;
            throw new HttpRequestException();
        }, TestContext.Current.CancellationToken));

        Assert.Equal(3, calls);
    }

    private static ResiliencePipeline CreatePipeline() =>
        new ResiliencePipelineBuilder().AddAdapterResilience(TimeSpan.Zero).Build();
}
