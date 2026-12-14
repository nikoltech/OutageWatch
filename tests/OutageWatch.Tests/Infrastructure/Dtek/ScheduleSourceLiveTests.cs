using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Dtek;

public class ScheduleSourceLiveTests
{
    private const string CityKey = "Dtek__City";
    private const string StreetKey = "Dtek__Street";
    private const string HouseKey = "Dtek__House";
    private const string NoRetries = "--Dtek:Resilience:Attempts=1";

    // asserts only the kind of result and prints nothing: the settings are private
    [Fact(Explicit = true)]
    [Trait("Browser", "live")]
    public async Task GetAsync_RealSite_ReturnsOk()
    {
        var settings = DotEnv.Read(CityKey, StreetKey, HouseKey);
        using var host = NotifierHost.Build(
            [
                $"--Dtek:City={settings[CityKey]}",
                $"--Dtek:Street={settings[StreetKey]}",
                $"--Dtek:House={settings[HouseKey]}",
                NoRetries,
            ]);
        await using var scope = host.Services.CreateAsyncScope();
        var source = scope.ServiceProvider.GetRequiredService<IScheduleSource>();

        var result = await source.GetAsync(TestContext.Current.CancellationToken);

        var ok = result as SourceResult.Ok;
        Assert.True(ok is not null, Describe(result));
        Assert.True(ok.Snapshot.Queues.Count >= 1, "The snapshot has no queues.");
    }

    // a failure reason is a code without personal data; any other result is named by its type only
    private static string Describe(SourceResult result) => result switch
    {
        SourceResult.Failed failed => $"Failed: {failed.Reason}",
        SourceResult.Unavailable unavailable => $"Unavailable: {unavailable.Reason}",
        _ => result.GetType().Name,
    };
}
