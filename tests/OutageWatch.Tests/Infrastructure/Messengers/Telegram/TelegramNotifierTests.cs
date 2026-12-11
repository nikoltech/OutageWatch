using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Notifier.Infrastructure.Messengers;
using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Notifier.Infrastructure.Messengers.Telegram;
using OutageWatch.Notifier.Infrastructure.Messengers.WhatsApp;
using OutageWatch.Tests.TestSupport;
using Telegram.Bot.Exceptions;

namespace OutageWatch.Tests.Infrastructure.Messengers.Telegram;

public class TelegramNotifierTests
{
    private const string BotToken = "123456:made-up-token";
    private const string ChatId = "-100987654";
    private const int Attempts = 3;
    private const string ShareUrlPrefix = "https://wa.me/?text=";
    private static readonly TimeSpan ClockStep = TimeSpan.FromSeconds(1);
    private static readonly DateTimeOffset CheckedAt = new(2031, 3, 10, 15, 40, 0, TimeSpan.FromHours(2));
    private static readonly DateTimeOffset Since = new(2031, 3, 10, 12, 5, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new();
    private readonly CollectingLogger _logs = new();

    [Fact]
    public async Task SendAsync_Success_SendsHtmlToTheChatWithTheTokenInThePath()
    {
        var handler = new StubTelegramHandler((_, _) => Task.FromResult(StubTelegramHandler.Sent()));

        var sent = await SendAsync(handler, new Notification.SourceRecovered(Since, CheckedAt));

        Assert.True(sent);
        var request = Assert.Single(handler.Requests);
        Assert.Equal($"/bot{BotToken}/sendMessage", request.Path);
        var body = JsonDocument.Parse(request.Body).RootElement;
        Assert.Equal(ChatId, body.GetProperty("chat_id").ToString());
        Assert.Equal("Html", body.GetProperty("parse_mode").GetString());
        Assert.Equal("✅ Графік знову доступний", body.GetProperty("text").GetString());
    }

    [Theory]
    [MemberData(nameof(ScheduleNotifications))]
    public async Task SendAsync_ScheduleNotification_AddsAWhatsAppButtonWithThePlainText(Notification notification)
    {
        var handler = new StubTelegramHandler((_, _) => Task.FromResult(StubTelegramHandler.Sent()));

        await SendAsync(handler, notification);

        var body = JsonDocument.Parse(Assert.Single(handler.Requests).Body).RootElement;
        var button = body.GetProperty("reply_markup").GetProperty("inline_keyboard")[0][0];
        Assert.Equal("В WhatsApp", button.GetProperty("text").GetString());
        var url = button.GetProperty("url").GetString()!;
        Assert.StartsWith(ShareUrlPrefix, url);
        var expected = WhatsAppFormatter.Format(MessageTextBuilder.Build(notification, Zones.Kyiv));
        Assert.Equal(expected, Uri.UnescapeDataString(url[ShareUrlPrefix.Length..]));
    }

    [Theory]
    [MemberData(nameof(ServiceNotifications))]
    public async Task SendAsync_ServiceNotification_HasNoButton(Notification notification)
    {
        var handler = new StubTelegramHandler((_, _) => Task.FromResult(StubTelegramHandler.Sent()));

        await SendAsync(handler, notification);

        var body = JsonDocument.Parse(Assert.Single(handler.Requests).Body).RootElement;
        Assert.False(body.TryGetProperty("reply_markup", out _));
    }

    [Fact]
    public async Task SendAsync_ServerErrorEveryTime_RetriesThenReturnsFalse()
    {
        var handler = new StubTelegramHandler((_, _) => Task.FromResult(
            StubTelegramHandler.Error(HttpStatusCode.BadGateway, "Bad Gateway")));

        var sent = await SendAsync(handler, new Notification.SourceRecovered(Since, CheckedAt));

        Assert.False(sent);
        Assert.Equal(Attempts, handler.Requests.Count);
    }

    [Fact]
    public async Task SendAsync_NetworkFailureEveryTime_RetriesThenReturnsFalse()
    {
        var handler = new StubTelegramHandler((_, _) => throw new HttpRequestException());

        var sent = await SendAsync(handler, new Notification.SourceRecovered(Since, CheckedAt));

        Assert.False(sent);
        Assert.Equal(Attempts, handler.Requests.Count);
    }

    [Fact]
    public async Task SendAsync_ServerErrorThenSuccess_ReturnsTrue()
    {
        var handler = new StubTelegramHandler((call, _) => Task.FromResult(call == 1
            ? StubTelegramHandler.Error(HttpStatusCode.InternalServerError, "Internal Server Error")
            : StubTelegramHandler.Sent()));

        var sent = await SendAsync(handler, new Notification.SourceRecovered(Since, CheckedAt));

        Assert.True(sent);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task SendAsync_TooManyRequests_WaitsRetryAfterBeforeTheNextAttempt()
    {
        const int RetryAfterSeconds = 5;
        var handler = new StubTelegramHandler((call, _) => Task.FromResult(call == 1
            ? StubTelegramHandler.Error(HttpStatusCode.TooManyRequests, "Too Many Requests", $$"""{"retry_after":{{RetryAfterSeconds}}}""")
            : StubTelegramHandler.Sent()));
        var start = _time.GetUtcNow();

        var sent = await SendAsync(handler, new Notification.SourceRecovered(Since, CheckedAt));

        Assert.True(sent);
        Assert.Equal(2, handler.Requests.Count);
        Assert.True(_time.GetUtcNow() - start >= TimeSpan.FromSeconds(RetryAfterSeconds), "The retry must wait for retry_after.");
    }

    [Fact]
    public async Task SendAsync_RetryAfterLongerThanAttemptTimeout_ReturnsFalseWithoutRetry()
    {
        var retryAfterSeconds = (int)TimeSpan.FromDays(2).TotalSeconds;
        var handler = new StubTelegramHandler((_, _) => Task.FromResult(StubTelegramHandler.Error(
            HttpStatusCode.TooManyRequests,
            "Too Many Requests",
            $$"""{"retry_after":{{retryAfterSeconds}}}""")));

        var sent = await SendAsync(handler, new Notification.SourceRecovered(Since, CheckedAt));

        Assert.False(sent);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task SendAsync_ClientError_ThrowsWithoutRetry(HttpStatusCode status)
    {
        var handler = new StubTelegramHandler((_, _) => Task.FromResult(StubTelegramHandler.Error(status, "Rejected")));

        var ex = await Assert.ThrowsAsync<ApiRequestException>(
            () => SendAsync(handler, new Notification.SourceRecovered(Since, CheckedAt)));

        Assert.Equal((int)status, ex.ErrorCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task SendAsync_AttemptHangs_TimesOutRetriesThenReturnsFalse()
    {
        var handler = new StubTelegramHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromHours(1), _time, ct);
            return StubTelegramHandler.Sent();
        });

        var sent = await SendAsync(handler, new Notification.SourceRecovered(Since, CheckedAt), "--Resilience:AttemptTimeout=00:00:10");

        Assert.False(sent);
        Assert.Equal(Attempts, handler.Requests.Count);
    }

    [Fact]
    public async Task SendAsync_FailuresInARow_OpenCircuitAndReturnFalseWithoutCalls()
    {
        var handler = new StubTelegramHandler((_, _) => Task.FromResult(
            StubTelegramHandler.Error(HttpStatusCode.BadGateway, "Bad Gateway")));
        using var host = BuildHost(handler);
        var notifier = host.Services.GetRequiredService<INotifier>();
        var notification = new Notification.SourceRecovered(Since, CheckedAt);

        await RunAsync(notifier.SendAsync(notification, TestContext.Current.CancellationToken));
        var sent = await RunAsync(notifier.SendAsync(notification, TestContext.Current.CancellationToken));

        Assert.False(sent);
        Assert.Equal(Attempts, handler.Requests.Count);
    }

    [Fact]
    public async Task SendAsync_MoreRequestsThanLimit_ReturnsFalseForTheExcess()
    {
        var handler = new StubTelegramHandler((_, _) => Task.FromResult(StubTelegramHandler.Sent()));
        using var host = BuildHost(handler, "--Resilience:MaxRequestsPerRun=1");
        var notifier = host.Services.GetRequiredService<INotifier>();
        var notification = new Notification.SourceRecovered(Since, CheckedAt);

        Assert.True(await RunAsync(notifier.SendAsync(notification, TestContext.Current.CancellationToken)));
        var sent = await RunAsync(notifier.SendAsync(notification, TestContext.Current.CancellationToken));

        Assert.False(sent);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task SendAsync_RunCancelled_PropagatesCancellation()
    {
        var handler = new StubTelegramHandler((_, _) => Task.FromResult(StubTelegramHandler.Sent()));
        using var host = BuildHost(handler);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => host.Services
            .GetRequiredService<INotifier>()
            .SendAsync(new Notification.SourceRecovered(Since, CheckedAt), cancelled.Token));
    }

    [Fact]
    public async Task SendAsync_SuccessAndFailure_LogsNeitherTokenNorChatNorText()
    {
        var failing = new StubTelegramHandler((_, _) => Task.FromResult(
            StubTelegramHandler.Error(HttpStatusCode.BadGateway, "Bad Gateway")));
        var succeeding = new StubTelegramHandler((_, _) => Task.FromResult(StubTelegramHandler.Sent()));
        var notification = new Notification.SourceRecovered(Since, CheckedAt);

        await SendAsync(succeeding, notification);
        await SendAsync(failing, notification);

        Assert.NotEmpty(_logs.Entries);
        Assert.DoesNotContain(_logs.Entries, entry => entry.Contains(BotToken) || entry.Contains(ChatId) || entry.Contains("Графік"));
        Assert.Contains(_logs.Entries, entry => entry.Contains(nameof(Notification.SourceRecovered)));
    }

    public static TheoryData<Notification> ScheduleNotifications()
    {
        var snapshot = Schedules.SnapshotOf(Schedules.Day(Schedules.FirstDay));

        return new()
        {
            new Notification.CurrentSchedule(snapshot, CheckedAt),
            new Notification.ScheduleChanged(snapshot, [], CheckedAt),
        };
    }

    public static TheoryData<Notification> ServiceNotifications() => new()
    {
        new Notification.QueuesChanged([Schedules.Queue], [Schedules.Queue, Schedules.OtherQueue], CheckedAt),
        new Notification.SourceUnavailable(new SourceResult.Unavailable("browser_failed"), Since, CheckedAt),
        new Notification.SourceRecovered(Since, CheckedAt),
    };

    private async Task<bool> SendAsync(
        StubTelegramHandler handler,
        Notification notification,
        string? extraArg = null)
    {
        using var host = BuildHost(handler, extraArg);

        return await RunAsync(host.Services.GetRequiredService<INotifier>().SendAsync(notification, TestContext.Current.CancellationToken));
    }

    private IHost BuildHost(StubTelegramHandler handler, string? extraArg = null)
    {
        var builder = NotifierHost.CreateBuilder(
        [
            "--Dtek:AddressForm=made-up",
            "--Dtek:House=1",
            "--Dtek:PageTimeout=00:00:01",
            "--Dtek:FactTimeout=00:00:01",
            "--Telegram:Enabled=true",
            $"--Telegram:BotToken={BotToken}",
            $"--Telegram:ChatId={ChatId}",
            "--Resilience:RetryDelay=00:00:00",
            "--Resilience:AttemptTimeout=1.00:00:00",
            .. extraArg is null ? (string[])[] : [extraArg],
        ]);
        builder.Services.AddSingleton<TimeProvider>(_time);
        builder.Services.AddSingleton<ILoggerProvider>(_logs);
        builder.Services.AddHttpClient(TelegramNotifier.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => handler);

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

    private sealed class CollectingLogger : ILoggerProvider, ILogger
    {
        private readonly List<string> _entries = [];

        public IReadOnlyList<string> Entries
        {
            get
            {
                lock (_entries)
                    return [.. _entries];
            }
        }

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (_entries)
                _entries.Add($"{formatter(state, exception)} {exception}");
        }

        public void Dispose()
        {
        }
    }
}
