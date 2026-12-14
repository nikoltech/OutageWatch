using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Notifier.Infrastructure.Dtek;
using OutageWatch.Notifier.Infrastructure.Dtek.Browser;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Dtek;

/// <summary>
/// ScheduleSourceOfflineTests drive the real browser code against a recording of the DTEK page.
/// They need Chromium, so they run only in the Playwright image: <c>docker compose -f compose.test.yaml run --rm --build offline-test</c>.
/// </summary>
public class ScheduleSourceOfflineTests
{
    private const string City = "made-up-city";
    private const string Street = "made-up-street";
    private const string HouseWithTwoQueues = "5";
    private const string HouseWithOutage = "6";
    private const string ChallengePage = "<html><script src=\"/_Incapsula_Resource\"></script></html>";
    private const string PageWithoutFact = "<html><script>const DisconSchedule = {};</script></html>";
    private const int Attempts = 3;

    [Fact(Explicit = true)]
    [Trait("Browser", "offline")]
    public async Task GetAsync_RecordedPage_ReturnsQueuesOfTheHouse()
    {
        var result = await GetAsync(HouseWithTwoQueues, RecordedDtekPages.Html(DtekFiles.ReadPage()));

        var snapshot = Assert.IsType<SourceResult.Ok>(result).Snapshot;
        Assert.Equal(["GPV1.1", "GPV2.2"], snapshot.Queues.Select(queue => queue.Queue.Value));
        Assert.All(snapshot.Queues, queue => Assert.Equal(new DateOnly(2026, 12, 9), queue.Today.Date));
        Assert.Equal(new DateTime(2026, 12, 9, 14, 53, 0), snapshot.UpdatedAt);
        Assert.Null(snapshot.AddressOutage);
    }

    [Fact(Explicit = true)]
    [Trait("Browser", "offline")]
    public async Task GetAsync_HouseWithOutage_ReturnsOutage()
    {
        var result = await GetAsync(HouseWithOutage, RecordedDtekPages.Html(DtekFiles.ReadPage()));

        var outage = Assert.IsType<SourceResult.Ok>(result).Snapshot.AddressOutage;
        Assert.Equal(new AddressOutage("2", "Reason A", new DateTime(2026, 12, 9, 8, 0, 0), null), outage);
    }

    [Fact(Explicit = true)]
    [Trait("Browser", "offline")]
    public async Task GetAsync_WafChallengePage_ReturnsBlocked()
    {
        var result = await GetAsync(HouseWithTwoQueues, RecordedDtekPages.Html(ChallengePage));

        Assert.IsType<SourceResult.Blocked>(result);
    }

    [Fact(Explicit = true)]
    [Trait("Browser", "offline")]
    public async Task GetAsync_PageWithoutFact_ReturnsScheduleMissing()
    {
        var result = await GetAsync(HouseWithTwoQueues, RecordedDtekPages.Html(PageWithoutFact));

        Assert.IsType<SourceResult.ScheduleMissing>(result);
    }

    [Fact(Explicit = true)]
    [Trait("Browser", "offline")]
    public async Task GetAsync_PageLoadAlwaysFails_RetriesThenReturnsUnavailable()
    {
        var loads = 0;

        var result = await GetAsync(HouseWithTwoQueues, route =>
        {
            loads++;
            return route.AbortAsync();
        });

        Assert.Equal(new SourceResult.Unavailable("browser_failed"), result);
        Assert.Equal(Attempts, loads);
    }

    private static async Task<SourceResult> GetAsync(string house, Func<Microsoft.Playwright.IRoute, Task> servePage)
    {
        var builder = NotifierHost.CreateBuilder(
        [
            $"--Dtek:City={City}",
            $"--Dtek:Street={Street}",
            $"--Dtek:House={DtekOptions.HousePrefix}{house}",
            "--Dtek:FactTimeout=00:00:00.5",
            "--Dtek:Resilience:RetryDelay=00:00:00",
        ]);
        builder.Services.AddSingleton<IPageSetup>(new RecordedDtekPages(servePage, DtekFiles.ReadAddress()));
        using var host = builder.Build();

        return await host.Services.GetRequiredService<IScheduleSource>().GetAsync(TestContext.Current.CancellationToken);
    }
}
