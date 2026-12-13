using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;
using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Infrastructure.Dtek.Browser;
using OutageWatch.Notifier.Infrastructure.Dtek.Parsing;
using OutageWatch.Notifier.Infrastructure.Schedule;
using Polly;
using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Registry;
using Polly.Timeout;

namespace OutageWatch.Notifier.Infrastructure.Dtek;

internal sealed class ScheduleSource(
    IOptions<DtekOptions> options,
    IOptions<ScheduleOptions> schedule,
    IPageSetup pageSetup,
    ResiliencePipelineProvider<string> pipelines,
    ILogger<ScheduleSource> logger) : IScheduleSource
{
    public const string PipelineName = "dtek-schedule";

    public async Task<SourceResult> GetAsync(CancellationToken ct)
    {
        RawPage raw;

        try
        {
            raw = await pipelines.GetPipeline(PipelineName).ExecuteAsync(ReadPageAsync, ct);
        }
        catch (BrokenCircuitException)
        {
            logger.LogWarning("DTEK circuit is open: the failures of this run stop further calls");
            return DtekFailure.ToResult(DtekFailure.CircuitOpen);
        }
        catch (RateLimiterRejectedException)
        {
            logger.LogWarning("DTEK request limit of this run is used up");
            return DtekFailure.ToResult(DtekFailure.RateLimited);
        }
        catch (Exception ex) when (IsTransient(ex))
        {
            // the type only: the message may quote the request body with the address
            logger.LogWarning("DTEK page could not be read: {ExceptionType}", ex.GetType().Name);
            return DtekFailure.ToResult(DtekFailure.BrowserFailed);
        }

        return ToResult(SnapshotParser.Parse(raw, options.Value.HouseKey, TimeZoneInfo.FindSystemTimeZoneById(schedule.Value.TimeZone!)));
    }

    // Playwright .NET reports its own timeouts as System.TimeoutException, not as PlaywrightException
    public static bool IsTransient(Exception ex) =>
        ex is PlaywrightException or TimeoutException or TimeoutRejectedException or HttpRequestException;

    private async ValueTask<RawPage> ReadPageAsync(CancellationToken ct)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        var page = await browser.NewPageAsync();
        await pageSetup.ApplyAsync(page);

        await page.GotoAsync(options.Value.Url!, new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = (float)options.Value.PageTimeout.TotalMilliseconds });
        ct.ThrowIfCancellationRequested();

        var fact = await TryReadFactAsync(page);
        if (fact is null)
            return new RawPage(await page.ContentAsync(), FactJson: null, AddressBody: "");

        return new RawPage(Html: "", fact, await FetchAddressAsync(page, options.Value.AddressForm!));
    }

    // the WAF challenge reloads the page by itself, so wait for the data rather than for a load event;
    // DisconSchedule is a top-level binding, not a window property
    private async Task<string?> TryReadFactAsync(IPage page)
    {
        try
        {
            await page.WaitForFunctionAsync(
                "() => typeof DisconSchedule !== 'undefined' && DisconSchedule.fact",
                null,
                new() { Timeout = (float)options.Value.FactTimeout.TotalMilliseconds });

            return await page.EvaluateAsync<string>("() => JSON.stringify(DisconSchedule.fact)");
        }
        catch (TimeoutException)
        {
            return null;
        }
    }

    // the request runs inside the page so it carries the page's cookies and CSRF token
    private static async Task<string> FetchAddressAsync(IPage page, string form)
    {
        var response = await page.EvaluateAsync<FetchResult>(
            """
            async body => {
              const csrf = document.querySelector('meta[name="csrf-token"]')?.content ?? '';
              const r = await fetch('/ua/ajax', {
                method: 'POST',
                body,
                headers: {
                  'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8',
                  'X-Requested-With': 'XMLHttpRequest',
                  'X-CSRF-Token': csrf,
                },
              });
              return { Body: await r.text() };
            }
            """,
            form);

        return response.Body;
    }

    private SourceResult ToResult(Parsed<Snapshot> parsed)
    {
        switch (parsed)
        {
            case Parsed<Snapshot>.Success success:
                return new SourceResult.Ok(success.Value);
            case Parsed<Snapshot>.Blocked:
                return new SourceResult.Blocked();
            case Parsed<Snapshot>.ScheduleMissing:
                return new SourceResult.ScheduleMissing();
            case Parsed<Snapshot>.Failure failure:
                if (failure.RejectedDate is not null)
                    logger.LogWarning("DTEK date has an unexpected format: {Date}", failure.RejectedDate);

                return DtekFailure.ToResult(failure.Reason);
            default:
                throw new UnreachableException();
        }
    }

    // Playwright fills the result through a parameterless constructor, so no positional record
    private sealed record FetchResult
    {
        public string Body { get; init; } = "";
    }
}
