using Microsoft.Extensions.Options;

namespace OutageWatch.Notifier.Runner;

public sealed class RunOptions
{
    public const string SectionName = "Run";

    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);
}

internal sealed class RunOptionsValidator : IValidateOptions<RunOptions>
{
    public ValidateOptionsResult Validate(string? name, RunOptions options) =>
        options.Timeout > TimeSpan.Zero
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"{RunOptions.SectionName}:{nameof(RunOptions.Timeout)} must be positive");
}
