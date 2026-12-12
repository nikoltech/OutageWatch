using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Infrastructure.State;

namespace OutageWatch.Tests.TestSupport;

internal static class StateCodecs
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public static readonly string Key = KeyOf(1);
    public static readonly string OtherKey = KeyOf(101);

    public static StateCodec Create(string? key = null, ILoggerProvider? logs = null) => new(
        Options.Create(new StateOptions { Enabled = true, Key = key ?? Key }),
        logs is null ? NullLogger<StateCodec>.Instance : new LoggerFactory([logs]).CreateLogger<StateCodec>());

    /// <summary>Seal encrypts any text the way the codec does, to craft values it must refuse.</summary>
    public static string Seal(string plain, string? key = null)
    {
        var plainBytes = Encoding.UTF8.GetBytes(plain);
        var packed = new byte[NonceSize + plainBytes.Length + TagSize];

        RandomNumberGenerator.Fill(packed.AsSpan(0, NonceSize));
        using var aes = new AesGcm(Convert.FromBase64String(key ?? Key), TagSize);
        aes.Encrypt(
            packed.AsSpan(0, NonceSize),
            plainBytes,
            packed.AsSpan(NonceSize, plainBytes.Length),
            packed.AsSpan(NonceSize + plainBytes.Length, TagSize));

        return Convert.ToBase64String(packed);
    }

    /// <summary>Describe renders a state as text: the domain lists compare by reference, so two equal states need this to be compared.</summary>
    public static string Describe(CheckState? state) =>
        state is null ? "null" : JsonSerializer.Serialize(StateDto.From(state));

    private static string KeyOf(int first) => Convert.ToBase64String([.. Enumerable.Range(first, StateOptions.KeySize).Select(i => (byte)i)]);
}
