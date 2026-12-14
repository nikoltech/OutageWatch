using System.Net;
using System.Security.Cryptography;
using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.State.GitHub;

public class GitHubVariableStateStoreLiveTests
{
    private const string PatKey = "State__GitHub__PAT";
    private const string RepositoryKey = "State__GitHub__Repository";
    private const string LiveVariable = "STATE_LIVE_TEST";
    private static readonly DateTimeOffset Since = new(2031, 3, 10, 12, 5, 0, TimeSpan.FromHours(2));

    // works only with its own variable, never with the real STATE
    [Fact(Explicit = true)]
    [Trait("GitHub", "live")]
    public async Task StateStore_RealRepositoryVariable_CreatesReadsAndUpdatesIt()
    {
        var settings = DotEnv.Read(PatKey, RepositoryKey);
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        using var host = NotifierHost.Build(
        [
            "--Dtek:City=made-up",
            "--Dtek:Street=made-up",
            "--Dtek:House=house:1",
            "--State:Enabled=true",
            $"--State:Key={key}",
            $"--State:GitHub:Repository={settings[RepositoryKey]}",
            $"--State:GitHub:PAT={settings[PatKey]}",
            $"--State:GitHub:Variable={LiveVariable}",
            "--State:GitHub:Resilience:Attempts=1",
        ]);
        var store = host.Services.GetRequiredService<IStateStore>();
        var ct = TestContext.Current.CancellationToken;
        using var github = GitHubClient(settings[PatKey]);
        var variablePath = $"repos/{settings[RepositoryKey]}/actions/variables/{LiveVariable}";
        var first = new CheckState(null, Since, false);
        var second = new CheckState(null, Since, true);

        await DeleteIfPresent(github, variablePath, ct);
        try
        {
            await ReadingMissingVariable_ReturnsNull(store, ct);
            await Writing_CreatesTheVariable(store, first, ct);
            await Reading_ReturnsTheSameState(store, first, ct);
            await WritingAgain_UpdatesTheVariable(store, second, ct);
            await Reading_ReturnsTheUpdatedState(store, second, ct);
        }
        finally
        {
            await DeleteIfPresent(github, variablePath, CancellationToken.None);
        }
    }

    private static async Task ReadingMissingVariable_ReturnsNull(IStateStore store, CancellationToken ct) =>
        Assert.Null(await store.LoadAsync(ct));

    private static async Task Writing_CreatesTheVariable(IStateStore store, CheckState state, CancellationToken ct) =>
        await store.SaveAsync(state, ct);

    private static async Task Reading_ReturnsTheSameState(IStateStore store, CheckState expected, CancellationToken ct) =>
        Assert.Equal(expected, await store.LoadAsync(ct));

    private static async Task WritingAgain_UpdatesTheVariable(IStateStore store, CheckState state, CancellationToken ct) =>
        await store.SaveAsync(state, ct);

    private static async Task Reading_ReturnsTheUpdatedState(IStateStore store, CheckState expected, CancellationToken ct) =>
        Assert.Equal(expected, await store.LoadAsync(ct));

    private static HttpClient GitHubClient(string pat)
    {
        var client = new HttpClient { BaseAddress = new Uri("https://api.github.com") };
        client.DefaultRequestHeaders.Authorization = new("Bearer", pat);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        client.DefaultRequestHeaders.UserAgent.ParseAdd("OutageWatch");
        return client;
    }

    private static async Task DeleteIfPresent(HttpClient github, string variablePath, CancellationToken ct)
    {
        using var response = await github.DeleteAsync(variablePath, ct);

        if (response.StatusCode is not (HttpStatusCode.NoContent or HttpStatusCode.NotFound))
            throw new InvalidOperationException($"Deleting the live test variable answered {(int)response.StatusCode}.");
    }
}
