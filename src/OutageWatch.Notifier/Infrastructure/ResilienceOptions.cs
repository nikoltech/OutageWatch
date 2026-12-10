using Microsoft.Extensions.Options;

namespace OutageWatch.Notifier.Infrastructure;

public sealed class ResilienceOptions
{
    public const string SectionName = "Resilience";

    public int Attempts { get; set; } = 3;

    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(2);

    public TimeSpan AttemptTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>BreakerFailures is the number of failures in a row after which an adapter stops calling until the run ends.</summary>
    public int BreakerFailures { get; set; } = 3;

    /// <summary>MaxRequestsPerRun caps the attempts an adapter makes in one run.</summary>
    public int MaxRequestsPerRun { get; set; } = 10;

    /// <summary>BlockedPause is the pause between runs after a blocked one; only read here, applied by the scheduling workflow.</summary>
    public TimeSpan BlockedPause { get; set; } = TimeSpan.FromMinutes(30);
}

internal sealed class ResilienceOptionsValidator : IValidateOptions<ResilienceOptions>
{
    // a circuit breaker cannot judge a streak shorter than two calls
    private const int MinBreakerFailures = 2;

    public ValidateOptionsResult Validate(string? name, ResilienceOptions options)
    {
        List<string> failures = [];

        if (options.Attempts < 1)
            failures.Add(Invalid(nameof(ResilienceOptions.Attempts), "at least 1"));

        if (options.RetryDelay < TimeSpan.Zero)
            failures.Add(Invalid(nameof(ResilienceOptions.RetryDelay), "not negative"));

        if (options.AttemptTimeout <= TimeSpan.Zero)
            failures.Add(Invalid(nameof(ResilienceOptions.AttemptTimeout), "positive"));

        if (options.BreakerFailures < MinBreakerFailures)
            failures.Add(Invalid(nameof(ResilienceOptions.BreakerFailures), $"at least {MinBreakerFailures}"));

        if (options.MaxRequestsPerRun < 1)
            failures.Add(Invalid(nameof(ResilienceOptions.MaxRequestsPerRun), "at least 1"));

        if (options.BlockedPause < TimeSpan.Zero)
            failures.Add(Invalid(nameof(ResilienceOptions.BlockedPause), "not negative"));

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static string Invalid(string setting, string requirement) =>
        $"{ResilienceOptions.SectionName}:{setting} must be {requirement}";
}
