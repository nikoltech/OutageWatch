#:package Microsoft.Playwright@1.65.2
#:property PublishAot=false

// Stage 0 feasibility spike: see context/features/00-spike.md. Deleted when the stage closes.
// Logs and artifacts of a public repo are public: never print or save the address or the sub-queue.

using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

const string ShutdownsUrl = "https://www.dtek-oem.com.ua/ua/shutdowns";

var outDir = Directory.CreateDirectory("spike-out").FullName;
var summary = new List<string>
{
    $"start_utc: {DateTime.UtcNow:O}",
    $"event: {Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME") ?? "local"}",
};
var clock = Stopwatch.StartNew();

using var playwright = await Playwright.CreateAsync();
await using var browser = await playwright.Chromium.LaunchAsync();
var page = await browser.NewPageAsync();

var response = await page.GotoAsync(ShutdownsUrl, new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 60_000 });
summary.Add($"http_status: {response?.Status}");

var factJson = await TryReadFactAsync(page);
if (factJson is null)
{
    var html = await page.ContentAsync();
    var blocked = Regex.IsMatch(html, "incapsula|imperva", RegexOptions.IgnoreCase);
    await File.WriteAllTextAsync(Path.Combine(outDir, blocked ? "waf.html" : "page.html"), html);
    summary.Add($"result: {(blocked ? "blocked" : "schedule_missing")}");
}
else
{
    var fact = JsonNode.Parse(factJson)!;
    await File.WriteAllTextAsync(Path.Combine(outDir, "schedule.json"), fact.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    summary.Add("result: ok");
    summary.Add($"update: {fact["update"]}");
    summary.Add($"days: {(fact["data"] as JsonObject)?.Count}");

    var form = Environment.GetEnvironmentVariable("DTEK_ADDRESS_FORM");
    if (!string.IsNullOrEmpty(form))
        summary.Add($"address_status: {await SaveAddressShapeAsync(page, form, outDir)}");
}
summary.Add($"elapsed_s: {clock.Elapsed.TotalSeconds:F1}");

summary.Add($"variable: {await TryWriteVariableAsync()}");

var report = string.Join('\n', summary);
Console.WriteLine(report);
await File.WriteAllTextAsync(Path.Combine(outDir, "summary.txt"), report);
if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } stepSummary)
    await File.AppendAllTextAsync(stepSummary, $"```\n{report}\n```\n");

// The WAF challenge reloads the page by itself, so wait for the data rather than for a load event.
static async Task<string?> TryReadFactAsync(IPage page)
{
    try
    {
        await page.WaitForFunctionAsync("() => window.DisconSchedule && window.DisconSchedule.fact", null, new() { Timeout = 30_000 });
        return await page.EvaluateAsync<string>("() => JSON.stringify(window.DisconSchedule.fact)");
    }
    catch (Exception e) when (e is TimeoutException or PlaywrightException)
    {
        return null;
    }
}

// The request runs inside the page so it carries the page's cookies and CSRF token.
static async Task<string> SaveAddressShapeAsync(IPage page, string form, string outDir)
{
    var raw = await page.EvaluateAsync<string>("""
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
          return r.status + '\n' + await r.text();
        }
        """, form);
    var status = raw[..raw.IndexOf('\n')];
    var body = raw[(raw.IndexOf('\n') + 1)..];

    JsonNode? shape;
    try
    {
        shape = Shape(JsonNode.Parse(body));
    }
    catch (JsonException)
    {
        shape = JsonValue.Create($"not json, {body.Length} chars");
    }
    await File.WriteAllTextAsync(Path.Combine(outDir, "address-shape.json"), shape?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? "null");
    return status;
}

// Keeps only structure: values become their JSON kind, and keys that are data
// (house numbers, sub-queue names) collapse into "<key>".
static JsonNode? Shape(JsonNode? node) => node switch
{
    JsonObject obj => ShapeObject(obj),
    JsonArray array => array.Count == 0 ? new JsonArray() : new JsonArray(Shape(array[0])),
    JsonValue value => JsonValue.Create(value.GetValueKind().ToString()),
    _ => null,
};

static JsonObject ShapeObject(JsonObject obj)
{
    var result = new JsonObject();
    foreach (var (key, value) in obj)
    {
        var name = Regex.IsMatch(key, "^[A-Za-z_][A-Za-z0-9_]*$") ? key : "<key>";
        if (!result.ContainsKey(name))
            result[name] = Shape(value);
    }
    return result;
}

static async Task<string> TryWriteVariableAsync()
{
    var pat = Environment.GetEnvironmentVariable("STATE_PAT");
    var repo = Environment.GetEnvironmentVariable("GITHUB_REPOSITORY");
    if (string.IsNullOrEmpty(pat) || string.IsNullOrEmpty(repo))
        return "skipped";

    using var http = new HttpClient { BaseAddress = new Uri("https://api.github.com/") };
    http.DefaultRequestHeaders.Authorization = new("Bearer", pat);
    http.DefaultRequestHeaders.UserAgent.ParseAdd("OutageWatch-spike");
    http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

    var body = new JsonObject { ["name"] = "SPIKE_TEST", ["value"] = DateTime.UtcNow.ToString("O") }.ToJsonString();
    var written = await http.PatchAsync($"repos/{repo}/actions/variables/SPIKE_TEST", Json(body));
    if (written.StatusCode == HttpStatusCode.NotFound)
        written = await http.PostAsync($"repos/{repo}/actions/variables", Json(body));
    var deleted = await http.DeleteAsync($"repos/{repo}/actions/variables/SPIKE_TEST");
    return $"write {(int)written.StatusCode}, delete {(int)deleted.StatusCode}";

    static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");
}
