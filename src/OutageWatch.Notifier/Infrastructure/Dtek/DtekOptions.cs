using Microsoft.Extensions.Options;
using OutageWatch.Notifier.Infrastructure.Resilience;

namespace OutageWatch.Notifier.Infrastructure.Dtek;

public sealed class DtekOptions
{
    public const string SectionName = "Dtek";

    /// <summary>Url is the page of DTEK with the schedule; it must be an absolute https address.</summary>
    public string? Url { get; set; }

    /// <summary>AddressForm is the urlencoded body of the <c>getHomeNum</c> request: city and street, no <c>updateFact</c>.</summary>
    public string? AddressForm { get; set; }

    /// <summary>House is the key of the watched house exactly as in DTEK's base.</summary>
    public string? House { get; set; }

    public TimeSpan PageTimeout { get; set; }

    public TimeSpan FactTimeout { get; set; }
}

internal sealed class DtekOptionsValidator(IOptions<ResilienceOptions> resilience) : IValidateOptions<DtekOptions>
{
    public ValidateOptionsResult Validate(string? name, DtekOptions options)
    {
        List<string> failures = [];

        if (!Uri.TryCreate(options.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps)
            failures.Add($"{DtekOptions.SectionName}:{nameof(DtekOptions.Url)} must be an absolute https address");

        if (string.IsNullOrWhiteSpace(options.AddressForm))
            failures.Add(Required(nameof(DtekOptions.AddressForm)));

        if (string.IsNullOrWhiteSpace(options.House))
            failures.Add(Required(nameof(DtekOptions.House)));

        if (!IsWithinAttempt(options.PageTimeout))
            failures.Add(TimeoutInvalid(nameof(DtekOptions.PageTimeout)));

        if (!IsWithinAttempt(options.FactTimeout))
            failures.Add(TimeoutInvalid(nameof(DtekOptions.FactTimeout)));

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private bool IsWithinAttempt(TimeSpan timeout) => timeout > TimeSpan.Zero && timeout < resilience.Value.AttemptTimeout;

    private static string TimeoutInvalid(string setting) =>
        $"{DtekOptions.SectionName}:{setting} must be positive and shorter than {ResilienceOptions.SectionName}:{nameof(ResilienceOptions.AttemptTimeout)}";

    private static string Required(string setting) => $"{DtekOptions.SectionName}:{setting} is required";
}
