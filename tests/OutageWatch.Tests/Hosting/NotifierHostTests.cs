using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Notifier.Infrastructure.Telegram;
using OutageWatch.Notifier.Runner;

namespace OutageWatch.Tests.Hosting;

public class NotifierHostTests
{
    private const string ChatIdValue = "chat-value";
    private const string UnparsableTimeout = "bad-value";
    private const string UnparsableFlag = "bad-flag";
    private const string ZeroTimeoutArg = "--Run:Timeout=00:00:00";
    private static readonly TimeSpan DefaultRunTimeout = TimeSpan.FromMinutes(5);

    [Fact]
    public void Build_DefaultConfiguration_RegistersCheckScheduleAndRunner()
    {
        using var host = NotifierHost.Build([]);
        using var scope = host.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ICheckSchedule>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<CheckRunner>());
    }

    [Fact]
    public void Build_ScopedServiceResolvedFromRoot_Throws()
    {
        using var host = NotifierHost.Build([]);

        Assert.Throws<InvalidOperationException>(() => host.Services.GetRequiredService<CheckRunner>());
    }

    [Fact]
    public void Build_SeveralSectionsInvalid_ReportsEverySetting()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => NotifierHost.Build([ZeroTimeoutArg, "--Telegram:Enabled=true"]));

        Assert.Contains(ex.Failures, f => f.Contains("Run:Timeout"));
        Assert.Contains(ex.Failures, f => f.Contains("Telegram:BotToken"));
    }

    [Fact]
    public void Build_NoRunTimeoutConfigured_UsesDefaultTimeout()
    {
        using var host = NotifierHost.Build([]);

        var options = host.Services.GetRequiredService<IOptions<RunOptions>>().Value;

        Assert.Equal(DefaultRunTimeout, options.Timeout);
    }

    [Fact]
    public void Build_TelegramDisabledWithoutSecrets_Succeeds()
    {
        using var host = NotifierHost.Build(["--Telegram:Enabled=false"]);

        Assert.False(host.Services.GetRequiredService<IOptions<TelegramOptions>>().Value.Enabled);
    }

    [Fact]
    public void Build_TelegramEnabledWithoutBotToken_ReportsSettingWithoutValues()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => NotifierHost.Build(["--Telegram:Enabled=true", $"--Telegram:ChatId={ChatIdValue}"]));

        var failure = Assert.Single(ex.Failures);
        Assert.Contains("Telegram:BotToken", failure);
        Assert.DoesNotContain(ChatIdValue, ex.Message);
    }

    [Fact]
    public void Build_NonPositiveRunTimeout_ReportsSetting()
    {
        var ex = Assert.Throws<OptionsValidationException>(() => NotifierHost.Build([ZeroTimeoutArg]));

        Assert.Contains("Run:Timeout", Assert.Single(ex.Failures));
    }

    [Fact]
    public void Build_UnparsableRunTimeout_ReportsSectionWithoutValue()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => NotifierHost.Build([$"--Run:Timeout={UnparsableTimeout}"]));

        Assert.Contains("Run", ex.Message);
        Assert.DoesNotContain(UnparsableTimeout, ex.Message);
    }

    [Fact]
    public void Build_UnparsableTelegramFlag_ReportsSectionWithoutValue()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => NotifierHost.Build([$"--Telegram:Enabled={UnparsableFlag}"]));

        Assert.Contains("Telegram", ex.Message);
        Assert.DoesNotContain(UnparsableFlag, ex.Message);
    }
}
