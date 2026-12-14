using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Notifier.Infrastructure;
using OutageWatch.Notifier.Infrastructure.Dtek;
using OutageWatch.Notifier.Infrastructure.Resilience;
using OutageWatch.Notifier.Infrastructure.Messengers.Telegram;
using OutageWatch.Notifier.Infrastructure.State.GitHub;
using OutageWatch.Notifier.Runner;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Hosting;

public class NotifierHostTests
{
    private const string ChatIdValue = "chat-value";
    private const string BotTokenValue = "token-value";
    private const string PatValue = "pat-value";
    private const string RepositoryValue = "made-up-owner/made-up-repo";
    private const string UnparsableTimeout = "bad-value";
    private const string UnparsableFlag = "bad-flag";
    private const string ZeroTimeoutArg = "--Run:Timeout=00:00:00";
    private const string DtekCityValue = "made-up-city";
    private const string DtekStreetValue = "made-up-street";
    private const string DtekHouseValue = "house:22/a";
    private static readonly TimeSpan DefaultRunTimeout = TimeSpan.FromMinutes(5);

    [Fact]
    public void Build_DefaultConfiguration_RegistersCheckScheduleAndRunner()
    {
        using var host = BuildWithDtek([]);
        using var scope = host.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ICheckSchedule>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<CheckRunner>());
    }

    [Fact]
    public void Build_ScopedServiceResolvedFromRoot_Throws()
    {
        using var host = BuildWithDtek([]);

        Assert.Throws<InvalidOperationException>(() => host.Services.GetRequiredService<CheckRunner>());
    }

    [Fact]
    public void Build_SeveralSectionsInvalid_ReportsEverySetting()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => BuildWithDtek([ZeroTimeoutArg, "--Telegram:Enabled=true"]));

        Assert.Contains(ex.Failures, f => f.Contains("Run:Timeout"));
        Assert.Contains(ex.Failures, f => f.Contains("Telegram:BotToken"));
    }

    [Fact]
    public void Build_NoRunTimeoutConfigured_UsesDefaultTimeout()
    {
        using var host = BuildWithDtek([]);

        var options = host.Services.GetRequiredService<IOptions<RunOptions>>().Value;

        Assert.Equal(DefaultRunTimeout, options.Timeout);
    }

    [Fact]
    public void Build_TelegramDisabledWithoutSecrets_Succeeds()
    {
        using var host = BuildWithDtek(["--Telegram:Enabled=false"]);

        Assert.False(host.Services.GetRequiredService<IOptions<TelegramOptions>>().Value.Enabled);
    }

    [Fact]
    public void Build_TelegramEnabledWithoutBotToken_ReportsSettingWithoutValues()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => BuildWithDtek(["--Telegram:Enabled=true", $"--Telegram:ChatId={ChatIdValue}"]));

        var failure = Assert.Single(ex.Failures);
        Assert.Contains("Telegram:BotToken", failure);
        Assert.DoesNotContain(ChatIdValue, ex.Message);
    }

    [Fact]
    public void Build_NonPositiveRunTimeout_ReportsSetting()
    {
        var ex = Assert.Throws<OptionsValidationException>(() => BuildWithDtek([ZeroTimeoutArg]));

        Assert.Contains("Run:Timeout", Assert.Single(ex.Failures));
    }

    [Fact]
    public void Build_UnparsableRunTimeout_ReportsSectionWithoutValue()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => BuildWithDtek([$"--Run:Timeout={UnparsableTimeout}"]));

        Assert.Contains("Run", ex.Message);
        Assert.DoesNotContain(UnparsableTimeout, ex.Message);
    }

    [Fact]
    public void Build_UnparsableTelegramFlag_ReportsSectionWithoutValue()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => BuildWithDtek([$"--Telegram:Enabled={UnparsableFlag}"]));

        Assert.Contains("Telegram", ex.Message);
        Assert.DoesNotContain(UnparsableFlag, ex.Message);
    }

    [Fact]
    public void Build_DtekSettingsMissing_ReportsEverySetting()
    {
        var ex = Assert.Throws<OptionsValidationException>(() => NotifierHost.Build([]));

        Assert.Contains(ex.Failures, f => f.Contains("Dtek:City"));
        Assert.Contains(ex.Failures, f => f.Contains("Dtek:Street"));
        Assert.Contains(ex.Failures, f => f.Contains("Dtek:House"));
    }

    [Fact]
    public void Build_DtekHouseMissing_ReportsSettingWithoutValues()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => NotifierHost.Build([$"--Dtek:City={DtekCityValue}", $"--Dtek:Street={DtekStreetValue}"]));

        Assert.Contains("Dtek:House", Assert.Single(ex.Failures));
        Assert.DoesNotContain(DtekCityValue, ex.Message);
        Assert.DoesNotContain(DtekStreetValue, ex.Message);
    }

    [Fact]
    public void Build_DtekConfigured_RegistersScheduleSource()
    {
        using var host = BuildWithDtek([]);

        Assert.NotNull(host.Services.GetRequiredService<IScheduleSource>());
    }

    [Fact]
    public void Build_NothingConfigured_ReadsDefaultsFromAppsettings()
    {
        using var host = BuildWithDtek([]);

        var dtek = host.Services.GetRequiredService<IOptions<DtekOptions>>().Value;
        Assert.Equal(3, dtek.Resilience.Attempts);
        Assert.Equal(TimeSpan.FromSeconds(30), dtek.Resilience.AttemptTimeout);
        Assert.Equal(3, dtek.Resilience.BreakerFailures);
        Assert.Equal(10, dtek.Resilience.MaxRequestsPerRun);
        Assert.Equal("https://www.dtek-oem.com.ua/ua/shutdowns", dtek.Url);
        Assert.Equal(TimeSpan.FromSeconds(15), dtek.PageTimeout);
        Assert.Equal(TimeSpan.FromSeconds(8), dtek.FactTimeout);
    }

    [Fact]
    public void ZoneId_KyivScheduleZone_ExistsInTheSystem() =>
        Assert.NotNull(TimeZoneInfo.FindSystemTimeZoneById(ScheduleTime.ZoneId));

    [Theory]
    [InlineData("--Telegram:Resilience:Attempts=1", "Telegram")]
    [InlineData("--State:GitHub:Resilience:Attempts=1", "State:GitHub")]
    public void Build_ModuleResilienceOverridden_ChangesOnlyThatModule(string arg, string module)
    {
        using var host = BuildWithDtek([.. EnabledModulesArgs(), arg]);

        var overridden = module == "Telegram"
            ? host.Services.GetRequiredService<IOptions<TelegramOptions>>().Value.Resilience
            : host.Services.GetRequiredService<IOptions<GitHubStateOptions>>().Value.Resilience;

        Assert.Equal(1, overridden.Attempts);
        Assert.Equal(3, host.Services.GetRequiredService<IOptions<DtekOptions>>().Value.Resilience.Attempts);
    }

    [Fact]
    public void Build_NothingConfigured_ReadsDefaultAlertAfter()
    {
        using var host = BuildWithDtek([]);

        var options = host.Services.GetRequiredService<IOptions<HealthOptions>>().Value;

        Assert.Equal(TimeSpan.FromMinutes(30), options.AlertAfter);
        Assert.Equal(TimeSpan.FromMinutes(30), options.BlockedPause);
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-00:05:00")]
    public void Build_AlertAfterNotPositive_ReportsSetting(string value)
    {
        var ex = Assert.Throws<OptionsValidationException>(() => BuildWithDtek([$"--Health:AlertAfter={value}"]));

        Assert.Contains("Health:AlertAfter", Assert.Single(ex.Failures));
    }

    [Fact]
    public void Build_BlockedPauseNegative_ReportsSetting()
    {
        var ex = Assert.Throws<OptionsValidationException>(() => BuildWithDtek(["--Health:BlockedPause=-00:05:00"]));

        Assert.Contains("Health:BlockedPause", Assert.Single(ex.Failures));
    }

    [Fact]
    public void Build_BlockedPauseZero_Passes()
    {
        using var host = BuildWithDtek(["--Health:BlockedPause=00:00:00"]);

        var options = host.Services.GetRequiredService<IOptions<HealthOptions>>().Value;

        Assert.Equal(TimeSpan.Zero, options.BlockedPause);
    }

    [Fact]
    public void Build_DefaultConfiguration_RegistersSingleTimeProvider()
    {
        using var host = BuildWithDtek([]);

        var providers = host.Services.GetServices<TimeProvider>();

        Assert.Same(TimeProvider.System, Assert.Single(providers));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-url")]
    [InlineData("http://example.test/shutdowns")]
    public void Build_DtekUrlInvalid_ReportsSetting(string url)
    {
        var ex = Assert.Throws<OptionsValidationException>(() => BuildWithDtek([$"--Dtek:Url={url}"]));

        Assert.Contains("Dtek:Url", Assert.Single(ex.Failures));
    }

    [Fact]
    public void Build_DtekTimeoutNotShorterThanAttempt_ReportsSetting()
    {
        var ex = Assert.Throws<OptionsValidationException>(
            () => BuildWithDtek(["--Dtek:Resilience:AttemptTimeout=00:00:10", "--Dtek:PageTimeout=00:00:10"]));

        Assert.Contains("Dtek:PageTimeout", Assert.Single(ex.Failures));
    }

    [Fact]
    public void Build_ResilienceSettingsInvalid_ReportsEverySetting()
    {
        var ex = Assert.Throws<OptionsValidationException>(() => BuildWithDtek(
            ["--Dtek:Resilience:Attempts=0", "--Dtek:Resilience:BreakerFailures=1", "--Dtek:Resilience:MaxRequestsPerRun=0"]));

        Assert.Contains(ex.Failures, f => f.Contains("Dtek:Resilience:Attempts"));
        Assert.Contains(ex.Failures, f => f.Contains("Dtek:Resilience:BreakerFailures"));
        Assert.Contains(ex.Failures, f => f.Contains("Dtek:Resilience:MaxRequestsPerRun"));
    }

    [Theory]
    [InlineData("--Telegram:Resilience:Attempts=0", "Telegram:Resilience:Attempts")]
    [InlineData("--State:GitHub:Resilience:Attempts=0", "State:GitHub:Resilience:Attempts")]
    public void Build_ModuleResilienceInvalid_ReportsFullPath(string arg, string setting)
    {
        var ex = Assert.Throws<OptionsValidationException>(() => BuildWithDtek([.. EnabledModulesArgs(), arg]));

        Assert.Contains(setting, Assert.Single(ex.Failures));
    }

    [Fact]
    public void Build_TelegramDisabledWithInvalidResilience_Builds()
    {
        using var host = BuildWithDtek(["--Telegram:Enabled=false", "--Telegram:Resilience:Attempts=0"]);

        Assert.NotNull(host);
    }

    private static string[] EnabledModulesArgs() =>
    [
        "--Telegram:Enabled=true",
        $"--Telegram:BotToken={BotTokenValue}",
        $"--Telegram:ChatId={ChatIdValue}",
        "--State:Enabled=true",
        $"--State:Key={StateCodecs.Key}",
        $"--State:GitHub:PAT={PatValue}",
        $"--State:GitHub:Repository={RepositoryValue}",
    ];

    private static IHost BuildWithDtek(string[] args) => NotifierHost.Build(
        [$"--Dtek:City={DtekCityValue}", $"--Dtek:Street={DtekStreetValue}", $"--Dtek:House={DtekHouseValue}", .. args]);
}
