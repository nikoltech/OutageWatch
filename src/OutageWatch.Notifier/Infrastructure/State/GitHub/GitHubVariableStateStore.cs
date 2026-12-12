using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Infrastructure.Resilience;
using Polly;
using Polly.Registry;
using Polly.Timeout;

namespace OutageWatch.Notifier.Infrastructure.State.GitHub;

/// <summary>GitHubVariableStateStore keeps the state, encrypted, in a GitHub Actions repository variable.</summary>
internal sealed class GitHubVariableStateStore(
    IHttpClientFactory httpClients,
    IOptions<GitHubStateOptions> options,
    StateCodec codec,
    ResiliencePipelineProvider<string> pipelines,
    ILogger<GitHubVariableStateStore> logger) : IStateStore
{
    public const string PipelineName = "state-github";
    public const string HttpClientName = "state-github";

    private static readonly JsonSerializerOptions ResponseJson = new(JsonSerializerDefaults.Web) { RespectNullableAnnotations = true };

    private readonly HttpClient _http = httpClients.CreateClient(HttpClientName);
    private readonly string _variablesPath = $"repos/{options.Value.Repository}/actions/variables";
    private readonly string _variable = options.Value.Variable!;

    public async Task<CheckState?> LoadAsync(CancellationToken ct)
    {
        var reply = await SendAsync(HttpMethod.Get, $"{_variablesPath}/{_variable}", null, ct);

        switch (reply.Status)
        {
            case HttpStatusCode.NotFound:
                logger.LogInformation("State: no saved state");
                return null;
            case HttpStatusCode.OK:
                var state = Decode(reply.Body);
                logger.LogInformation("State: loaded");
                return state;
            default:
                throw Rejected(reply.Status);
        }
    }

    public async Task SaveAsync(CheckState state, CancellationToken ct)
    {
        var body = new { name = _variable, value = codec.Encode(state) };

        var update = await SendAsync(HttpMethod.Patch, $"{_variablesPath}/{_variable}", body, ct);
        if (update.Status == HttpStatusCode.NoContent)
        {
            logger.LogInformation("State: updated");
            return;
        }

        if (update.Status != HttpStatusCode.NotFound)
            throw Rejected(update.Status);

        var create = await SendAsync(HttpMethod.Post, _variablesPath, body, ct);
        if (create.Status != HttpStatusCode.Created)
            throw Rejected(create.Status);

        logger.LogInformation("State: created");
    }

    public static void ConfigurePipeline(ResiliencePipelineBuilder builder, ResilienceOptions options, TimeProvider time)
    {
        builder.AddAdapterResilience(options, time, IsRetryable);

        // the telemetry would log exception messages
        builder.TelemetryListener = null;
    }

    private static bool IsRetryable(Exception ex) => ex switch
    {
        TimeoutRejectedException => true,
        HttpRequestException { StatusCode: null } => true,
        HttpRequestException { StatusCode: >= HttpStatusCode.InternalServerError } => true,
        _ => false,
    };

    private static HttpRequestException Rejected(HttpStatusCode status) =>
        new($"GitHub answered the state request with status {(int)status}.", null, status);

    private CheckState? Decode(string body)
    {
        try
        {
            var variable = JsonSerializer.Deserialize<VariableDto>(body, ResponseJson);
            if (variable is not null)
                return codec.Decode(variable.Value);
        }
        catch (JsonException)
        {
        }

        logger.LogWarning("State: the stored value cannot be read");
        return null;
    }

    private async Task<Reply> SendAsync(HttpMethod method, string path, object? body, CancellationToken ct) =>
        await pipelines.GetPipeline(PipelineName).ExecuteAsync(
            async token =>
            {
                using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
                using var response = await _http.SendAsync(request, token);

                // HttpClient does not throw on a status, but the pipeline retries only exceptions
                if (response.StatusCode >= HttpStatusCode.InternalServerError)
                    throw Rejected(response.StatusCode);

                return new Reply(response.StatusCode, await response.Content.ReadAsStringAsync(token));
            },
            ct);

    private sealed record Reply(HttpStatusCode Status, string Body);

    private sealed class VariableDto
    {
        public required string Value { get; init; }
    }
}
