using Microsoft.Extensions.Options;

namespace OutageWatch.Notifier.Infrastructure.Dtek;

public sealed class DtekOptions
{
    public const string SectionName = "Dtek";

    /// <summary>AddressForm is the urlencoded body of the <c>getHomeNum</c> request: city and street, no <c>updateFact</c>.</summary>
    public string? AddressForm { get; set; }

    /// <summary>House is the key of the watched house exactly as in DTEK's base.</summary>
    public string? House { get; set; }
}

internal sealed class DtekOptionsValidator : IValidateOptions<DtekOptions>
{
    public ValidateOptionsResult Validate(string? name, DtekOptions options)
    {
        List<string> failures = [];

        if (string.IsNullOrWhiteSpace(options.AddressForm))
            failures.Add(Required(nameof(DtekOptions.AddressForm)));

        if (string.IsNullOrWhiteSpace(options.House))
            failures.Add(Required(nameof(DtekOptions.House)));

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static string Required(string setting) => $"{DtekOptions.SectionName}:{setting} is required";
}
