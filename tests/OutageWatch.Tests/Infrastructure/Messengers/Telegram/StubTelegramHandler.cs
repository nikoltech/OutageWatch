using System.Net;
using System.Text;

namespace OutageWatch.Tests.Infrastructure.Messengers.Telegram;

internal sealed class StubTelegramHandler(Func<int, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    private const string SentMessage =
        """{"ok":true,"result":{"message_id":1,"date":1700000000,"chat":{"id":1,"type":"private"}}}""";

    public List<SentRequest> Requests { get; } = [];

    public static HttpResponseMessage Sent() => Json(HttpStatusCode.OK, SentMessage);

    public static HttpResponseMessage Error(HttpStatusCode status, string description, string parameters = "{}") =>
        Json(status, $$"""{"ok":false,"error_code":{{(int)status}},"description":"{{description}}","parameters":{{parameters}}}""");

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
        Requests.Add(new SentRequest(request.RequestUri!.AbsolutePath, body));

        return await respond(Requests.Count, ct);
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    public sealed record SentRequest(string Path, string Body);
}
