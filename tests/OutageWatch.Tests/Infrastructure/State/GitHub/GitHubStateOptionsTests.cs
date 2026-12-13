using OutageWatch.Notifier.Infrastructure.Resilience;
using OutageWatch.Notifier.Infrastructure.State.GitHub;

namespace OutageWatch.Tests.Infrastructure.State.GitHub;

public class GitHubStateOptionsTests
{
    private const string Repository = "made-up-owner/made-up.repo";
    private const string Pat = "made-up-pat";
    private const string Variable = "STATE";

    private static readonly GitHubStateOptionsValidator Validator = new();

    [Fact]
    public void Validate_AllSettingsValid_Succeeds()
    {
        var result = Validator.Validate(null, Options());

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("no-slash")]
    [InlineData("a/b/c")]
    [InlineData("owner/")]
    [InlineData("/repo")]
    [InlineData("owner/re po")]
    [InlineData("owner/repo\n")]
    public void Validate_RepositoryNotOwnerSlashRepo_NamesTheSetting(string? repository)
    {
        var result = Validator.Validate(null, Options(repository: repository));

        Assert.Contains("State:GitHub:Repository", Assert.Single(result.Failures!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Validate_PatEmpty_NamesTheSetting(string? pat)
    {
        var result = Validator.Validate(null, Options(pat: pat));

        Assert.Contains("State:GitHub:PAT", Assert.Single(result.Failures!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1STATE")]
    [InlineData("MY-STATE")]
    [InlineData("MY STATE")]
    [InlineData("GITHUB_STATE")]
    [InlineData("github_state")]
    public void Validate_VariableNotAGitHubName_NamesTheSetting(string? variable)
    {
        var result = Validator.Validate(null, Options(variable: variable));

        Assert.Contains("State:GitHub:Variable", Assert.Single(result.Failures!));
    }

    [Theory]
    [InlineData("STATE")]
    [InlineData("_state_2")]
    [InlineData("STATE_LIVE_TEST")]
    public void Validate_VariableIsAGitHubName_Succeeds(string variable)
    {
        var result = Validator.Validate(null, Options(variable: variable));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_NothingSet_ReportsEverySettingWithoutValues()
    {
        var result = Validator.Validate(null, new GitHubStateOptions { Resilience = ValidResilience });

        Assert.Equal(3, result.Failures!.Count());
    }

    private static GitHubStateOptions Options(string? repository = Repository, string? pat = Pat, string? variable = Variable) =>
        new() { Repository = repository, PAT = pat, Variable = variable, Resilience = ValidResilience };

    private static ResilienceOptions ValidResilience => new()
    {
        Attempts = 3,
        AttemptTimeout = TimeSpan.FromSeconds(30),
        BreakerFailures = 3,
        MaxRequestsPerRun = 10,
    };
}
