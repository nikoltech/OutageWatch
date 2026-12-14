using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Notifier.Infrastructure.State;
using OutageWatch.Notifier.Infrastructure.State.GitHub;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.State;

public class DependencyInjectionTests
{
    private static readonly string[] DtekArgs = ["--Dtek:City=made-up", "--Dtek:Street=made-up", "--Dtek:House=house:1"];

    private static readonly string[] StateArgs =
    [
        "--State:Enabled=true",
        $"--State:Key={StateCodecs.Key}",
        "--State:GitHub:Repository=made-up-owner/made-up-repo",
        "--State:GitHub:PAT=made-up-pat",
    ];

    [Fact]
    public void AddState_Enabled_RegistersGitHubVariableStateStore()
    {
        using var host = NotifierHost.Build([.. DtekArgs, .. StateArgs]);

        Assert.IsType<GitHubVariableStateStore>(host.Services.GetRequiredService<IStateStore>());
    }

    [Fact]
    public void AddState_Disabled_RegistersInMemoryStateStore()
    {
        using var host = NotifierHost.Build([.. DtekArgs, "--State:Enabled=false"]);

        Assert.IsType<InMemoryStateStore>(host.Services.GetRequiredService<IStateStore>());
    }

    [Fact]
    public void AddState_NotConfigured_RegistersInMemoryStateStoreWithoutKeys()
    {
        using var host = NotifierHost.Build(DtekArgs);

        Assert.IsType<InMemoryStateStore>(host.Services.GetRequiredService<IStateStore>());
        Assert.False(host.Services.GetRequiredService<IOptions<StateOptions>>().Value.Enabled);
    }

    [Fact]
    public void Build_EnabledWithoutKeys_ReportsEverySettingWithoutValues()
    {
        var ex = Assert.Throws<OptionsValidationException>(() => NotifierHost.Build([.. DtekArgs, "--State:Enabled=true"]));

        Assert.Contains(ex.Failures, failure => failure.Contains("State:Key"));
        Assert.Contains(ex.Failures, failure => failure.Contains("State:GitHub:Repository"));
        Assert.Contains(ex.Failures, failure => failure.Contains("State:GitHub:PAT"));
    }

    [Fact]
    public void Build_EnabledWithInvalidKey_ReportsSettingWithoutValue()
    {
        const string BadKey = "bad-key-value";

        var ex = Assert.Throws<OptionsValidationException>(
            () => NotifierHost.Build([.. DtekArgs, .. StateArgs, $"--State:Key={BadKey}"]));

        Assert.Contains("State:Key", Assert.Single(ex.Failures));
        Assert.DoesNotContain(BadKey, ex.Message);
    }

    [Fact]
    public void Build_UnparsableEnabledFlag_ReportsSectionWithoutValue()
    {
        const string BadFlag = "bad-flag";

        var ex = Assert.Throws<OptionsValidationException>(
            () => NotifierHost.Build([.. DtekArgs, $"--State:Enabled={BadFlag}"]));

        Assert.Contains("State", ex.Message);
        Assert.DoesNotContain(BadFlag, ex.Message);
    }

    [Fact]
    public void Build_EnabledNothingElseConfigured_ReadsVariableNameFromAppsettings()
    {
        using var host = NotifierHost.Build([.. DtekArgs, .. StateArgs]);

        Assert.Equal("STATE", host.Services.GetRequiredService<IOptions<GitHubStateOptions>>().Value.Variable);
    }
}
