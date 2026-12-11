using Microsoft.Playwright;
using OutageWatch.Notifier.Infrastructure.Dtek.Browser;
using OutageWatch.Notifier.Infrastructure.Dtek;

namespace OutageWatch.Tests.Infrastructure.Dtek;

/// <summary>RecordedDtekPages serves the DTEK page and the address response from files, and refuses every other request.</summary>
internal sealed class RecordedDtekPages(Func<IRoute, Task> servePage, string addressBody) : IPageSetup
{
    public async Task ApplyAsync(IPage page)
    {
        // a later route wins, so the catch-all goes first
        await page.RouteAsync("**/*", route => route.AbortAsync());
        await page.RouteAsync("**/ua/shutdowns", servePage);
        await page.RouteAsync("**/ua/ajax", route => route.FulfillAsync(new()
        {
            Status = 200,
            ContentType = "application/json",
            Body = addressBody,
        }));
    }

    public static Func<IRoute, Task> Html(string html) => route => route.FulfillAsync(new()
    {
        Status = 200,
        ContentType = "text/html; charset=utf-8",
        Body = html,
    });
}
