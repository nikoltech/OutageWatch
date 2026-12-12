using System.Net;
using System.Text;

namespace OutageWatch.Tests.Infrastructure.State.GitHub;

internal sealed class StubGitHubHandler(Func<int, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    public List<SentRequest> Requests { get; } = [];

    // the shape of the "get a repository variable" answer in GitHub's REST documentation
    public static HttpResponseMessage Variable(string value) => Json(
        HttpStatusCode.OK,
        $$"""{"name":"STATE","value":"{{value}}","created_at":"2031-03-10T12:00:00Z","updated_at":"2031-03-10T12:05:00Z"}""");

    public static HttpResponseMessage NotFound() => Json(
        HttpStatusCode.NotFound,
        """{"message":"Not Found","documentation_url":"https://docs.github.com/rest","status":"404"}""");

    public static HttpResponseMessage Status(HttpStatusCode status) => new(status);

    public static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
        var headers = request.Headers.ToDictionary(header => header.Key, header => string.Join(" ", header.Value));
        Requests.Add(new SentRequest(request.Method, request.RequestUri!, body, headers));

        return await respond(Requests.Count, ct);
    }

    public sealed record SentRequest(HttpMethod Method, Uri Uri, string Body, IReadOnlyDictionary<string, string> Headers);
}
