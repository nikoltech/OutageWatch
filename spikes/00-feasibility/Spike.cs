#:package Microsoft.Playwright@1.65.2
#:property PublishAot=false

// Spike for context/features/00-feasibility.md.
// Logs and artifacts of a public repo are public: never print or save the address or the sub-queue.

using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

var report = new Report("out");
report.Add("start_utc", DateTime.UtcNow.ToString("O"));
report.Add("event", Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME") ?? "local");
var clock = Stopwatch.StartNew();
await Check.RunAsync(report, "dtek", () => Dtek.CheckAsync(report));
report.Add("elapsed_s", clock.Elapsed.TotalSeconds.ToString("F1"));

await Check.RunAsync(report, "variable", () => RepoVariable.CheckAsync(report));

await report.PublishAsync();

// A failed check must not lose the report: record it and go on, but fail the run.
static class Check
{
    public static async Task RunAsync(Report report, string name, Func<Task> check)
    {
        try
        {
            await check();
        }
        catch (Exception e)
        {
            // Type only: a message may quote the address, and the report is public.
            report.Add($"{name}_error", e.GetType().Name);
            Environment.ExitCode = 1;
        }
    }
}

static class Dtek
{
    const string ShutdownsUrl = "https://www.dtek-oem.com.ua/ua/shutdowns";

    public static async Task CheckAsync(Report report)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        var page = await browser.NewPageAsync();

        var scheduleFound = await CheckScheduleAsync(page, report);
        if (scheduleFound && Environment.GetEnvironmentVariable("Dtek__AddressForm") is { Length: > 0 } addressForm)
            await CheckAddressAsync(page, addressForm, report);
    }

    static async Task<bool> CheckScheduleAsync(IPage page, Report report)
    {
        var response = await page.GotoAsync(ShutdownsUrl, new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 60_000 });
        report.Add("http_status", response?.Status.ToString());

        var factJson = await TryReadFactAsync(page);
        if (factJson is null)
        {
            var html = await page.ContentAsync();
            var result = Classify(html);
            report.Add("result", result);
            await report.SaveAsync($"{result}.html", html);
            return false;
        }

        var fact = JsonNode.Parse(factJson)!;
        report.Add("result", "ok");
        report.Add("update", fact["update"]?.ToString());
        report.Add("days", (fact["data"] as JsonObject)?.Count.ToString());
        await report.SaveJsonAsync("schedule.json", fact);
        return true;
    }

    // The request runs inside the page so it carries the page's cookies and CSRF token.
    static async Task CheckAddressAsync(IPage page, string form, Report report)
    {
        var response = await page.EvaluateAsync<FetchResult>("""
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
              return { Status: r.status, Body: await r.text() };
            }
            """, form);

        report.Add("address_status", response.Status.ToString());
        await report.SaveJsonAsync("address-shape.json", JsonShape.Of(response.Body));
    }

    // The WAF challenge reloads the page by itself, so wait for the data rather than for a load event.
    // DisconSchedule is a top-level `let`/`const`, not a window property: refer to it by name.
    static async Task<string?> TryReadFactAsync(IPage page)
    {
        try
        {
            await page.WaitForFunctionAsync("() => typeof DisconSchedule !== 'undefined' && DisconSchedule.fact", null, new() { Timeout = 30_000 });
            return await page.EvaluateAsync<string>("() => JSON.stringify(DisconSchedule.fact)");
        }
        catch (Exception e) when (e is TimeoutException or PlaywrightException)
        {
            return null;
        }
    }

    // A normal page also loads an Incapsula script, so the WAF marker counts only when the schedule markup is absent.
    static string Classify(string html) =>
        html.Contains("DisconSchedule") ? "schedule_unreadable"
        : Regex.IsMatch(html, "incapsula|imperva", RegexOptions.IgnoreCase) ? "blocked"
        : "unexpected_page";

    // Playwright fills the result through a parameterless constructor, so no positional record.
    public record FetchResult
    {
        public int Status { get; init; }
        public string Body { get; init; } = "";
    }
}

// Keeps only structure: values become their JSON kind, and keys that are data
// (house numbers, sub-queue names) collapse into "<key>".
static class JsonShape
{
    public static JsonNode? Of(string json)
    {
        try
        {
            return Of(JsonNode.Parse(json));
        }
        catch (JsonException)
        {
            return JsonValue.Create($"not json, {json.Length} chars");
        }
    }

    static JsonNode? Of(JsonNode? node) => node switch
    {
        JsonObject obj => OfObject(obj),
        JsonArray array => array.Count == 0 ? new JsonArray() : new JsonArray(Of(array[0])),
        JsonValue value => JsonValue.Create(value.GetValueKind().ToString()),
        _ => null,
    };

    static JsonObject OfObject(JsonObject obj)
    {
        var result = new JsonObject();
        foreach (var (key, value) in obj)
        {
            var name = IsFieldName(key) ? key : "<key>";
            if (!result.ContainsKey(name))
                result[name] = Of(value);
        }
        return result;
    }

    static bool IsFieldName(string key) => Regex.IsMatch(key, "^[A-Za-z_][A-Za-z0-9_]*$");
}

// Writes and deletes a throwaway variable: proves the PAT can do both and leaves nothing behind.
static class RepoVariable
{
    const string Name = "SPIKE_TEST";

    public static async Task CheckAsync(Report report)
    {
        var pat = Environment.GetEnvironmentVariable("State__GitHub__PAT");
        var repo = Environment.GetEnvironmentVariable("GITHUB_REPOSITORY");
        if (string.IsNullOrEmpty(pat) || string.IsNullOrEmpty(repo))
        {
            report.Add("variable", "skipped");
            return;
        }

        using var github = CreateClient(pat);
        var body = new JsonObject { ["name"] = Name, ["value"] = DateTime.UtcNow.ToString("O") }.ToJsonString();

        var written = await github.PatchAsync($"repos/{repo}/actions/variables/{Name}", JsonContent(body));
        if (written.StatusCode == HttpStatusCode.NotFound)
            written = await github.PostAsync($"repos/{repo}/actions/variables", JsonContent(body));
        var deleted = await github.DeleteAsync($"repos/{repo}/actions/variables/{Name}");

        report.Add("variable", $"write {(int)written.StatusCode}, delete {(int)deleted.StatusCode}");
    }

    static HttpClient CreateClient(string pat)
    {
        var client = new HttpClient { BaseAddress = new Uri("https://api.github.com/") };
        client.DefaultRequestHeaders.Authorization = new("Bearer", pat);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("OutageWatch-spike");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    static StringContent JsonContent(string body) => new(body, Encoding.UTF8, "application/json");
}

// Collects "key: value" lines and output files; the workflow copies summary.txt to the Actions run page.
class Report(string directory)
{
    static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };
    readonly List<string> _lines = [];

    public void Add(string key, string? value) => _lines.Add($"{key}: {value}");

    public Task SaveAsync(string fileName, string content)
    {
        Directory.CreateDirectory(directory);
        return File.WriteAllTextAsync(Path.Combine(directory, fileName), content);
    }

    public Task SaveJsonAsync(string fileName, JsonNode? json) =>
        SaveAsync(fileName, json?.ToJsonString(Indented) ?? "null");

    public async Task PublishAsync()
    {
        var text = string.Join('\n', _lines);
        Console.WriteLine(text);
        await SaveAsync("summary.txt", text);
    }
}
