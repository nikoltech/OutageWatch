using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Notifier.Infrastructure.State;
using OutageWatch.Notifier.Infrastructure.State.GitHub;
using OutageWatch.Tests.TestSupport;
using Polly.Timeout;

namespace OutageWatch.Tests.Infrastructure.State.GitHub;

public class GitHubVariableStateStoreTests
{
    private const string Pat = "made-up-pat-value";
    private const string VariablePath = "/repos/made-up-owner/made-up-repo/actions/variables/STATE";
    private const string VariablesPath = "/repos/made-up-owner/made-up-repo/actions/variables";
    private const int Attempts = 3;
    private static readonly TimeSpan ClockStep = TimeSpan.FromSeconds(1);
    private static readonly DateTimeOffset Since = new(2031, 3, 10, 12, 5, 0, TimeSpan.FromHours(2));
    private static readonly CheckState SavedState = new(Schedules.SnapshotOf(Schedules.DayOff(Schedules.FirstDay, 3)), Since, true);

    private readonly FakeTimeProvider _time = new();
    private readonly CollectingLogger _logs = new();

    [Fact]
    public async Task LoadAsync_VariableExists_ReturnsTheStateAndSendsAuthorizedRequest()
    {
        var handler = Handler((_, _) => Task.FromResult(StubGitHubHandler.Variable(StateCodecs.Create().Encode(SavedState))));

        var state = await LoadAsync(handler);

        Assert.Equal(StateCodecs.Describe(SavedState), StateCodecs.Describe(state));
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("api.github.com", request.Uri.Host);
        Assert.Equal(VariablePath, request.Uri.AbsolutePath);
        Assert.Equal($"Bearer {Pat}", request.Headers["Authorization"]);
        Assert.Contains("application/vnd.github+json", request.Headers["Accept"]);
        Assert.Equal("2022-11-28", request.Headers["X-GitHub-Api-Version"]);
        Assert.Contains("OutageWatch", request.Headers["User-Agent"]);
    }

    [Fact]
    public async Task LoadAsync_VariableMissing_ReturnsNull()
    {
        var handler = Handler((_, _) => Task.FromResult(StubGitHubHandler.NotFound()));

        var state = await LoadAsync(handler);

        Assert.Null(state);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-encrypted")]
    public async Task LoadAsync_ValueNotReadable_ReturnsNullAndWarns(string value)
    {
        var handler = Handler((_, _) => Task.FromResult(StubGitHubHandler.Variable(value)));

        var state = await LoadAsync(handler);

        Assert.Null(state);
        Assert.Contains(_logs.Entries, entry => entry.Contains("cannot be read"));
    }

    [Theory]
    [InlineData("""{"name":"STATE"}""")]
    [InlineData("""{"name":"STATE","value":null}""")]
    [InlineData("not json")]
    public async Task LoadAsync_ResponseWithoutValue_ReturnsNullAndWarns(string body)
    {
        var handler = Handler((_, _) => Task.FromResult(StubGitHubHandler.Json(HttpStatusCode.OK, body)));

        var state = await LoadAsync(handler);

        Assert.Null(state);
        Assert.Contains(_logs.Entries, entry => entry.Contains("cannot be read"));
    }

    [Fact]
    public async Task LoadAsync_ServerErrorThenValue_ReturnsTheState()
    {
        var value = StateCodecs.Create().Encode(SavedState);
        var handler = Handler((call, _) => Task.FromResult(
            call == 1 ? StubGitHubHandler.Status(HttpStatusCode.ServiceUnavailable) : StubGitHubHandler.Variable(value)));

        var state = await LoadAsync(handler);

        Assert.NotNull(state);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task LoadAsync_ServerErrorEveryTime_RetriesThenThrows()
    {
        var handler = Handler((_, _) => Task.FromResult(StubGitHubHandler.Status(HttpStatusCode.BadGateway)));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => LoadAsync(handler));

        Assert.Equal(HttpStatusCode.BadGateway, ex.StatusCode);
        Assert.Equal(Attempts, handler.Requests.Count);
    }

    [Fact]
    public async Task LoadAsync_NetworkFailureEveryTime_RetriesThenThrows()
    {
        var handler = Handler((_, _) => Task.FromException<HttpResponseMessage>(new HttpRequestException("made-up network failure")));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => LoadAsync(handler));

        Assert.Null(ex.StatusCode);
        Assert.Equal(Attempts, handler.Requests.Count);
    }

    [Fact]
    public async Task LoadAsync_AttemptsTimeOutEveryTime_RetriesThenThrows()
    {
        var handler = Handler(async (_, ct) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return StubGitHubHandler.NotFound();
        });

        await Assert.ThrowsAsync<TimeoutRejectedException>(() => LoadAsync(handler, "--Resilience:AttemptTimeout=00:00:05"));

        Assert.Equal(Attempts, handler.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    public async Task LoadAsync_ClientError_ThrowsWithoutRetry(HttpStatusCode status)
    {
        var handler = Handler((_, _) => Task.FromResult(StubGitHubHandler.Status(status)));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => LoadAsync(handler));

        Assert.Equal(status, ex.StatusCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task LoadAsync_Cancelled_Throws()
    {
        var handler = Handler((_, _) => Task.FromResult(StubGitHubHandler.NotFound()));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => LoadAsync(handler, cancellation: cts.Token));
    }

    [Fact]
    public async Task SaveAsync_VariableExists_PatchesTheEncryptedState()
    {
        var handler = Handler((_, _) => Task.FromResult(StubGitHubHandler.Status(HttpStatusCode.NoContent)));

        await SaveAsync(handler, SavedState);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Patch, request.Method);
        Assert.Equal(VariablePath, request.Uri.AbsolutePath);
        Assert.Equal($"Bearer {Pat}", request.Headers["Authorization"]);
        var body = JsonDocument.Parse(request.Body).RootElement;
        Assert.Equal("STATE", body.GetProperty("name").GetString());
        var stored = StateCodecs.Create().Decode(body.GetProperty("value").GetString()!);
        Assert.Equal(StateCodecs.Describe(SavedState), StateCodecs.Describe(stored));
    }

    [Fact]
    public async Task SaveAsync_VariableMissing_CreatesIt()
    {
        var handler = Handler((call, _) => Task.FromResult(
            call == 1 ? StubGitHubHandler.NotFound() : StubGitHubHandler.Status(HttpStatusCode.Created)));

        await SaveAsync(handler, SavedState);

        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal(HttpMethod.Patch, handler.Requests[0].Method);
        var post = handler.Requests[1];
        Assert.Equal(HttpMethod.Post, post.Method);
        Assert.Equal(VariablesPath, post.Uri.AbsolutePath);
        var body = JsonDocument.Parse(post.Body).RootElement;
        Assert.Equal("STATE", body.GetProperty("name").GetString());
        Assert.NotNull(StateCodecs.Create().Decode(body.GetProperty("value").GetString()!));
    }

    [Fact]
    public async Task SaveAsync_ServerErrorEveryTime_RetriesThenThrows()
    {
        var handler = Handler((_, _) => Task.FromResult(StubGitHubHandler.Status(HttpStatusCode.InternalServerError)));

        await Assert.ThrowsAsync<HttpRequestException>(() => SaveAsync(handler, SavedState));

        Assert.Equal(Attempts, handler.Requests.Count);
    }

    [Fact]
    public async Task SaveAsync_NetworkFailureEveryTime_RetriesThenThrows()
    {
        var handler = Handler((_, _) => Task.FromException<HttpResponseMessage>(new HttpRequestException("made-up network failure")));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => SaveAsync(handler, SavedState));

        Assert.Null(ex.StatusCode);
        Assert.Equal(Attempts, handler.Requests.Count);
    }

    [Fact]
    public async Task SaveAsync_PatchTimesOutEveryTime_RetriesThenThrows()
    {
        var handler = Handler(async (_, ct) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return StubGitHubHandler.Status(HttpStatusCode.NoContent);
        });

        await Assert.ThrowsAsync<TimeoutRejectedException>(() => SaveAsync(handler, SavedState, "--Resilience:AttemptTimeout=00:00:05"));

        Assert.Equal(Attempts, handler.Requests.Count);
    }

    [Fact]
    public async Task SaveAsync_CreateTimesOutEveryTime_RetriesCreateThenThrows()
    {
        var handler = Handler(async (call, ct) =>
        {
            if (call == 1)
                return StubGitHubHandler.NotFound();

            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return StubGitHubHandler.Status(HttpStatusCode.Created);
        });

        await Assert.ThrowsAsync<TimeoutRejectedException>(() => SaveAsync(handler, SavedState, "--Resilience:AttemptTimeout=00:00:05"));

        Assert.Equal(1 + Attempts, handler.Requests.Count);
    }

    [Fact]
    public async Task SaveAsync_CreateNetworkFailureEveryTime_RetriesCreateThenThrows()
    {
        var handler = Handler((call, _) => call == 1
            ? Task.FromResult(StubGitHubHandler.NotFound())
            : Task.FromException<HttpResponseMessage>(new HttpRequestException("made-up network failure")));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => SaveAsync(handler, SavedState));

        Assert.Null(ex.StatusCode);
        Assert.Equal(1 + Attempts, handler.Requests.Count);
    }

    [Fact]
    public async Task SaveAsync_CreateRejected_ThrowsWithoutRetry()
    {
        var handler = Handler((call, _) => Task.FromResult(
            call == 1 ? StubGitHubHandler.NotFound() : StubGitHubHandler.Status(HttpStatusCode.UnprocessableEntity)));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => SaveAsync(handler, SavedState));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, ex.StatusCode);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task SaveAsync_Unauthorized_ThrowsWithoutRetry()
    {
        var handler = Handler((_, _) => Task.FromResult(StubGitHubHandler.Status(HttpStatusCode.Unauthorized)));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => SaveAsync(handler, SavedState));

        Assert.Equal(HttpStatusCode.Unauthorized, ex.StatusCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task SaveAsync_Cancelled_Throws()
    {
        var handler = Handler((_, _) => Task.FromResult(StubGitHubHandler.Status(HttpStatusCode.NoContent)));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SaveAsync(handler, SavedState, cancellation: cts.Token));
    }

    [Fact]
    public async Task Store_SuccessAndFailure_LogsNeitherPatNorKeyNorValue()
    {
        var handler = Handler((call, _) => Task.FromResult(StubGitHubHandler.Status(
            call == 1 ? HttpStatusCode.NoContent : HttpStatusCode.BadGateway)));

        await SaveAsync(handler, SavedState);
        var saved = JsonDocument.Parse(handler.Requests[0].Body).RootElement.GetProperty("value").GetString()!;
        await Assert.ThrowsAsync<HttpRequestException>(() => LoadAsync(handler));

        Assert.NotEmpty(_logs.Entries);
        Assert.All(_logs.Entries, entry =>
        {
            Assert.DoesNotContain(Pat, entry);
            Assert.DoesNotContain(StateCodecs.Key, entry);
            Assert.DoesNotContain(saved, entry);
        });
    }

    private static StubGitHubHandler Handler(Func<int, CancellationToken, Task<HttpResponseMessage>> respond) => new(respond);

    private async Task<CheckState?> LoadAsync(StubGitHubHandler handler, string? extraArg = null, CancellationToken? cancellation = null)
    {
        using var host = BuildHost(handler, extraArg);
        var store = host.Services.GetRequiredService<IStateStore>();

        return await RunAsync(store.LoadAsync(cancellation ?? TestContext.Current.CancellationToken));
    }

    private async Task SaveAsync(StubGitHubHandler handler, CheckState state, string? extraArg = null, CancellationToken? cancellation = null)
    {
        using var host = BuildHost(handler, extraArg);
        var store = host.Services.GetRequiredService<IStateStore>();

        await RunAsync(store.SaveAsync(state, cancellation ?? TestContext.Current.CancellationToken));
    }

    private IHost BuildHost(StubGitHubHandler handler, string? extraArg = null)
    {
        var builder = NotifierHost.CreateBuilder(
        [
            "--Dtek:AddressForm=made-up",
            "--Dtek:House=1",
            "--Dtek:PageTimeout=00:00:01",
            "--Dtek:FactTimeout=00:00:01",
            "--State:Enabled=true",
            $"--State:Key={StateCodecs.Key}",
            "--State:GitHub:Repository=made-up-owner/made-up-repo",
            $"--State:GitHub:PAT={Pat}",
            "--Resilience:RetryDelay=00:00:00",
            "--Resilience:AttemptTimeout=1.00:00:00",
            .. extraArg is null ? (string[])[] : [extraArg],
        ]);
        builder.Services.AddSingleton<TimeProvider>(_time);
        builder.Services.AddSingleton<ILoggerProvider>(_logs);
        builder.Services.AddHttpClient(GitHubVariableStateStore.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => handler);

        return builder.Build();
    }

    // advances the fake clock until the task completes, so a delay or timeout never waits for real time
    private async Task<T> RunAsync<T>(Task<T> task)
    {
        while (!task.IsCompleted)
        {
            _time.Advance(ClockStep);
            await Task.Yield();
        }

        return await task;
    }

    private async Task RunAsync(Task task)
    {
        while (!task.IsCompleted)
        {
            _time.Advance(ClockStep);
            await Task.Yield();
        }

        await task;
    }
}
