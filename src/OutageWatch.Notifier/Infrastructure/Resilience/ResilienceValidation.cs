namespace OutageWatch.Notifier.Infrastructure.Resilience;

internal static class ResilienceValidation
{
    // a circuit breaker cannot judge a streak shorter than two calls
    private const int MinBreakerFailures = 2;

    public static IEnumerable<string> Failures(ResilienceOptions options, string sectionPath)
    {
        if (options.Attempts < 1)
            yield return Invalid(sectionPath, nameof(ResilienceOptions.Attempts), "at least 1");

        if (options.RetryDelay < TimeSpan.Zero)
            yield return Invalid(sectionPath, nameof(ResilienceOptions.RetryDelay), "not negative");

        if (options.AttemptTimeout <= TimeSpan.Zero)
            yield return Invalid(sectionPath, nameof(ResilienceOptions.AttemptTimeout), "positive");

        if (options.BreakerFailures < MinBreakerFailures)
            yield return Invalid(sectionPath, nameof(ResilienceOptions.BreakerFailures), $"at least {MinBreakerFailures}");

        if (options.MaxRequestsPerRun < 1)
            yield return Invalid(sectionPath, nameof(ResilienceOptions.MaxRequestsPerRun), "at least 1");
    }

    private static string Invalid(string sectionPath, string setting, string requirement) =>
        $"{sectionPath}:{setting} must be {requirement}";
}
