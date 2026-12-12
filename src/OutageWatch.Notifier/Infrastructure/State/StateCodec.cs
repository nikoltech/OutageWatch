using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;

namespace OutageWatch.Notifier.Infrastructure.State;

/// <summary>StateCodec turns a <see cref="CheckState"/> into an encrypted string and back; it does not know where the string is kept.</summary>
internal sealed class StateCodec(IOptions<StateOptions> options, ILogger<StateCodec> logger)
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    // numbers are refused for enums: the default converter would accept any of them
    private static readonly JsonSerializerOptions Json = new()
    {
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    private readonly byte[] _key = Convert.FromBase64String(options.Value.Key!);

    public string Encode(CheckState state)
    {
        var plain = JsonSerializer.SerializeToUtf8Bytes(StateDto.From(state), Json);
        var packed = new byte[NonceSize + plain.Length + TagSize];

        RandomNumberGenerator.Fill(packed.AsSpan(0, NonceSize));
        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(
            packed.AsSpan(0, NonceSize),
            plain,
            packed.AsSpan(NonceSize, plain.Length),
            packed.AsSpan(NonceSize + plain.Length, TagSize));

        return Convert.ToBase64String(packed);
    }

    /// <summary>Decode returns the stored state, or null with a warning when the value cannot be read.</summary>
    public CheckState? Decode(string value)
    {
        var state = TryRead(value);

        if (state is null)
            logger.LogWarning("State: the stored value cannot be read");

        return state;
    }

    private CheckState? TryRead(string value)
    {
        try
        {
            var packed = Convert.FromBase64String(value);
            if (packed.Length < NonceSize + TagSize)
                return null;

            var plain = new byte[packed.Length - NonceSize - TagSize];
            using var aes = new AesGcm(_key, TagSize);
            aes.Decrypt(
                packed.AsSpan(0, NonceSize),
                packed.AsSpan(NonceSize, plain.Length),
                packed.AsSpan(NonceSize + plain.Length, TagSize),
                plain);

            var dto = JsonSerializer.Deserialize<StateDto>(plain, Json);
            return dto is { Version: StateDto.CurrentVersion } ? dto.ToState() : null;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or JsonException or ArgumentException)
        {
            return null;
        }
    }
}
