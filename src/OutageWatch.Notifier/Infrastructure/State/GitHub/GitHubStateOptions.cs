using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using OutageWatch.Notifier.Infrastructure.Resilience;

namespace OutageWatch.Notifier.Infrastructure.State.GitHub;

public sealed class GitHubStateOptions
{
    public const string SectionName = $"{StateOptions.SectionName}:GitHub";

    public const string ResiliencePath = $"{SectionName}:{nameof(Resilience)}";

    /// <summary>Repository is <c>owner/repo</c>, the one whose variable holds the state.</summary>
    public string? Repository { get; set; }

    /// <summary>PAT is a fine-grained token of that repository with "Variables: Read and write".</summary>
    public string? PAT { get; set; }

    public string? Variable { get; set; }

    public ResilienceOptions Resilience { get; set; } = new();
}

internal sealed partial class GitHubStateOptionsValidator : IValidateOptions<GitHubStateOptions>
{
    private const string ReservedPrefix = "GITHUB_";

    public ValidateOptionsResult Validate(string? name, GitHubStateOptions options)
    {
        List<string> failures = [];

        if (options.Repository is null || !RepositoryFormat().IsMatch(options.Repository))
            failures.Add(Invalid(nameof(GitHubStateOptions.Repository), "of the form owner/repo"));

        if (string.IsNullOrWhiteSpace(options.PAT))
            failures.Add(Invalid(nameof(GitHubStateOptions.PAT), "set"));

        if (options.Variable is null
            || !VariableFormat().IsMatch(options.Variable)
            || options.Variable.StartsWith(ReservedPrefix, StringComparison.OrdinalIgnoreCase))
            failures.Add(Invalid(nameof(GitHubStateOptions.Variable), $"a GitHub variable name: letters, digits and _, not starting with a digit or {ReservedPrefix}"));

        failures.AddRange(ResilienceValidation.Failures(options.Resilience, GitHubStateOptions.ResiliencePath));

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    [GeneratedRegex(@"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+\z")]
    private static partial Regex RepositoryFormat();

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*\z")]
    private static partial Regex VariableFormat();

    private static string Invalid(string setting, string requirement) =>
        $"{GitHubStateOptions.SectionName}:{setting} must be {requirement}";
}
