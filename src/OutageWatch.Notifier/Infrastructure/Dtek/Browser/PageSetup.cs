using Microsoft.Playwright;

namespace OutageWatch.Notifier.Infrastructure.Dtek.Browser;

/// <summary>IPageSetup shapes the traffic of a page before it opens; tests replace it to serve a recording.</summary>
internal interface IPageSetup
{
    Task ApplyAsync(IPage page);
}

internal sealed class SkipHeavyResources : IPageSetup
{
    // the WAF check and the schedule live in scripts, so scripts are never blocked
    private static readonly string[] SkippedResourceTypes = ["image", "font", "media"];

    public Task ApplyAsync(IPage page) => page.RouteAsync("**/*", route =>
        SkippedResourceTypes.Contains(route.Request.ResourceType) ? route.AbortAsync() : route.ContinueAsync());
}
