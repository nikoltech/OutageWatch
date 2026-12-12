using Microsoft.Extensions.Options;

namespace OutageWatch.Core.Application;

public sealed class HealthOptions
{
    public const string SectionName = "Health";

    /// <summary>AlertAfter is how long a temporary source failure may last before the owner is told.</summary>
    public TimeSpan AlertAfter { get; set; }

    /// <summary>BlockedPause is how long the source is left alone after a Blocked result; zero means no pause.</summary>
    public TimeSpan BlockedPause { get; set; }
}

internal sealed class HealthOptionsValidator : IValidateOptions<HealthOptions>
{
    public ValidateOptionsResult Validate(string? name, HealthOptions options)
    {
        List<string> failures = [];

        if (options.AlertAfter <= TimeSpan.Zero)
            failures.Add($"{HealthOptions.SectionName}:{nameof(HealthOptions.AlertAfter)} must be positive");

        if (options.BlockedPause < TimeSpan.Zero)
            failures.Add($"{HealthOptions.SectionName}:{nameof(HealthOptions.BlockedPause)} must be not negative");

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
