using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Notifier;
using Polly.Registry;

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

    [Fact]
    public void Host_RegistersAdapterPipeline()
    {
        using var host = NotifierHost.Build([]);

        var provider = host.Services.GetRequiredService<ResiliencePipelineProvider<string>>();

        Assert.NotNull(provider.GetPipeline(AdapterResilience.PipelineName));
    }

    private static Polly.ResiliencePipeline CreatePipeline()
    {
        var services = new ServiceCollection().AddAdapterResilience(TimeSpan.Zero).BuildServiceProvider();
        return services.GetRequiredService<ResiliencePipelineProvider<string>>().GetPipeline(AdapterResilience.PipelineName);
    }
}
