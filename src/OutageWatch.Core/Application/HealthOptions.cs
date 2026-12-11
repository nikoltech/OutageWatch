using Microsoft.Extensions.Options;

namespace OutageWatch.Core.Application;

public sealed class HealthOptions
{
    public const string SectionName = "Health";

    /// <summary>AlertAfter is how long a temporary source failure may last before the owner is told.</summary>
    public TimeSpan AlertAfter { get; set; }
}

internal sealed class HealthOptionsValidator : IValidateOptions<HealthOptions>
{
    public ValidateOptionsResult Validate(string? name, HealthOptions options) => options.AlertAfter > TimeSpan.Zero
        ? ValidateOptionsResult.Success
        : ValidateOptionsResult.Fail($"{HealthOptions.SectionName}:{nameof(HealthOptions.AlertAfter)} must be positive");
}
