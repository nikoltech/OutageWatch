using Microsoft.Extensions.Options;
using OutageWatch.Notifier.Infrastructure.Resilience;

namespace OutageWatch.Notifier.Infrastructure.Dtek;

public sealed class DtekOptions
{
    public const string SectionName = "Dtek";

    public const string ResiliencePath = $"{SectionName}:{nameof(Resilience)}";

    /// <summary>HousePrefix starts <see cref="House"/>: a short secret alone would let log masking hide it in any public text.</summary>
    public const string HousePrefix = "house:";

    /// <summary>Url is the page of DTEK with the schedule; it must be an absolute https address.</summary>
    public string? Url { get; set; }

    /// <summary>City is the locality exactly as in the suggestions of the DTEK site.</summary>
    public string? City { get; set; }

    /// <summary>Street is the street exactly as in the suggestions of the DTEK site.</summary>
    public string? Street { get; set; }

    /// <summary>House is <see cref="HousePrefix"/> followed by the key of the watched house exactly as in DTEK's base.</summary>
    public string? House { get; set; }

    /// <summary>HouseKey is <see cref="House"/> without its prefix; valid only after validation.</summary>
    public string HouseKey => House![HousePrefix.Length..];

    public TimeSpan PageTimeout { get; set; }

    public TimeSpan FactTimeout { get; set; }

    public ResilienceOptions Resilience { get; set; } = new();
}

internal sealed class DtekOptionsValidator : IValidateOptions<DtekOptions>
{
    public ValidateOptionsResult Validate(string? name, DtekOptions options)
    {
        List<string> failures = [];

        if (!Uri.TryCreate(options.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps)
            failures.Add($"{DtekOptions.SectionName}:{nameof(DtekOptions.Url)} must be an absolute https address");

        if (string.IsNullOrWhiteSpace(options.City))
            failures.Add(Required(nameof(DtekOptions.City)));

        if (string.IsNullOrWhiteSpace(options.Street))
            failures.Add(Required(nameof(DtekOptions.Street)));

        if (!HasHouseKey(options.House))
            failures.Add($"{DtekOptions.SectionName}:{nameof(DtekOptions.House)} must be {DtekOptions.HousePrefix} followed by the house key");

        var attemptTimeout = options.Resilience.AttemptTimeout;

        if (!IsWithinAttempt(options.PageTimeout, attemptTimeout))
            failures.Add(TimeoutInvalid(nameof(DtekOptions.PageTimeout)));

        if (!IsWithinAttempt(options.FactTimeout, attemptTimeout))
            failures.Add(TimeoutInvalid(nameof(DtekOptions.FactTimeout)));

        failures.AddRange(ResilienceValidation.Failures(options.Resilience, DtekOptions.ResiliencePath));

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static bool HasHouseKey(string? house) =>
        house is not null
        && house.StartsWith(DtekOptions.HousePrefix, StringComparison.Ordinal)
        && !string.IsNullOrWhiteSpace(house[DtekOptions.HousePrefix.Length..]);

    private static bool IsWithinAttempt(TimeSpan timeout, TimeSpan attemptTimeout) => timeout > TimeSpan.Zero && timeout < attemptTimeout;

    private static string TimeoutInvalid(string setting) =>
        $"{DtekOptions.SectionName}:{setting} must be positive and shorter than {DtekOptions.ResiliencePath}:{nameof(ResilienceOptions.AttemptTimeout)}";

    private static string Required(string setting) => $"{DtekOptions.SectionName}:{setting} is required";
}
