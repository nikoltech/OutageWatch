using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Notifier.Infrastructure.Telegram;
using OutageWatch.Notifier.Runner;

namespace OutageWatch.Tests;

public class NotifierHostTests
{
    [Fact]
    public void Build_RegistersCheckScheduleAndRunner()
    {
        using var host = NotifierHost.Build([]);
        using var scope = host.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ICheckSchedule>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<CheckRunner>());
    }

    [Fact]
    public void Build_RejectsResolvingScopedServicesFromRoot()
    {
        using var host = NotifierHost.Build([]);

        Assert.Throws<InvalidOperationException>(() => host.Services.GetRequiredService<CheckRunner>());
    }

    [Fact]
    public void Build_ReportsFailuresOfSeveralSections()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => NotifierHost.Build(["--Run:Timeout=00:00:00", "--Telegram:Enabled=true"]));

        Assert.Contains(ex.Failures, f => f.Contains("Run:Timeout"));
        Assert.Contains(ex.Failures, f => f.Contains("Telegram:BotToken"));
    }

    [Fact]
    public void Build_LoadsRunTimeoutFromAppsettings()
    {
        using var host = NotifierHost.Build([]);

        var options = host.Services.GetRequiredService<IOptions<RunOptions>>().Value;

        Assert.Equal(TimeSpan.FromMinutes(5), options.Timeout);
    }

    [Fact]
    public void Build_AllowsDisabledTelegramWithoutSecrets()
    {
        using var host = NotifierHost.Build(["--Telegram:Enabled=false"]);

        Assert.False(host.Services.GetRequiredService<IOptions<TelegramOptions>>().Value.Enabled);
    }

    [Fact]
    public void Build_RejectsEnabledTelegramWithoutBotToken()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => NotifierHost.Build(["--Telegram:Enabled=true", "--Telegram:ChatId=chat-value"]));

        var failure = Assert.Single(ex.Failures);
        Assert.Contains("Telegram:BotToken", failure);
        Assert.DoesNotContain("chat-value", ex.Message);
    }

    [Fact]
    public void Build_RejectsNonPositiveRunTimeout()
    {
        var ex = Assert.Throws<OptionsValidationException>(() => NotifierHost.Build(["--Run:Timeout=00:00:00"]));

        Assert.Contains("Run:Timeout", Assert.Single(ex.Failures));
    }

    [Fact]
    public void Build_ReportsUnparsableSettingByNameWithoutValue()
    {
        var ex = Assert.Throws<OptionsValidationException>(() => NotifierHost.Build(["--Run:Timeout=bad-value"]));

        Assert.Contains("Run", ex.Message);
        Assert.DoesNotContain("bad-value", ex.Message);
    }

    [Fact]
    public void Build_ReportsUnparsableTelegramFlagBySectionWithoutValue()
    {
        var ex = Assert.Throws<OptionsValidationException>(() => NotifierHost.Build(["--Telegram:Enabled=bad-flag"]));

        Assert.Contains("Telegram", ex.Message);
        Assert.DoesNotContain("bad-flag", ex.Message);
    }

    [Fact]
    public async Task RunAsync_RunsCheckOnce()
    {
        var check = new FakeCheck();
        var runner = CreateRunner(check, TimeSpan.FromMinutes(5));

        await runner.RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, check.Runs);
    }

    [Fact]
    public async Task RunAsync_CancelsCheckAfterTimeoutWithoutThrowing()
    {
        var check = new FakeCheck { Hang = true };
        var runner = CreateRunner(check, TimeSpan.FromMilliseconds(50));

        await runner.RunAsync(TestContext.Current.CancellationToken);

        Assert.True(check.WasCancelled);
    }

    [Fact]
    public async Task RunAsync_PropagatesCancellationFromCaller()
    {
        var check = new FakeCheck { Hang = true };
        var runner = CreateRunner(check, TimeSpan.FromMinutes(5));
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cts.CancelAfter(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => runner.RunAsync(cts.Token));
    }

    [Fact]
    public async Task RunAsync_PropagatesCheckFailure()
    {
        var runner = CreateRunner(new FakeCheck { Fail = true }, TimeSpan.FromMinutes(5));

        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync(TestContext.Current.CancellationToken));
    }

    private static CheckRunner CreateRunner(ICheckSchedule check, TimeSpan timeout) =>
        new(check, Options.Create(new RunOptions { Timeout = timeout }), NullLogger<CheckRunner>.Instance);

    private sealed class FakeCheck : ICheckSchedule
    {
        public int Runs { get; private set; }
        public bool Hang { get; init; }
        public bool Fail { get; init; }
        public bool WasCancelled { get; private set; }

        public async Task RunAsync(CancellationToken ct)
        {
            Runs++;

            if (Fail)
                throw new InvalidOperationException();

            if (Hang)
                await HangUntilCancelledAsync(ct);
        }

        private async Task HangUntilCancelledAsync(CancellationToken ct)
        {
            try
            {
                await Task.Delay(Timeout.Infinite, ct);
            }
            catch (OperationCanceledException)
            {
                WasCancelled = true;
                throw;
            }
        }
    }
}
