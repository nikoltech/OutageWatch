using Microsoft.Extensions.Options;

namespace OutageWatch.Notifier.Infrastructure.State;

public sealed class StateOptions
{
    public const string SectionName = "State";
    internal const int KeySize = 32;

    /// <summary>Enabled keeps the state between runs in a GitHub repository variable; off, it lives in memory.</summary>
    public bool Enabled { get; set; }

    /// <summary>Key is the AES-GCM key: 32 bytes, base64.</summary>
    public string? Key { get; set; }
}

internal sealed class StateOptionsValidator : IValidateOptions<StateOptions>
{
    public ValidateOptionsResult Validate(string? name, StateOptions options)
    {
        if (!options.Enabled || IsValidKey(options.Key))
            return ValidateOptionsResult.Success;

        return ValidateOptionsResult.Fail(
            $"{StateOptions.SectionName}:{nameof(StateOptions.Key)} must be base64 of exactly {StateOptions.KeySize} bytes " +
            $"when {StateOptions.SectionName}:{nameof(StateOptions.Enabled)} is true");
    }

    private static bool IsValidKey(string? key)
    {
        Span<byte> buffer = stackalloc byte[StateOptions.KeySize * 2];

        return key is not null && Convert.TryFromBase64String(key, buffer, out var written) && written == StateOptions.KeySize;
    }
}
