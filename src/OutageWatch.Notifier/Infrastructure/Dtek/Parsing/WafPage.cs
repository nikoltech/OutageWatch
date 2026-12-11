using System.Text.RegularExpressions;

namespace OutageWatch.Notifier.Infrastructure.Dtek.Parsing;

internal static partial class WafPage
{
    /// <summary>IsChallenge tells a WAF page from a normal one: a normal page also loads an Incapsula script, but carries the schedule markup.</summary>
    public static bool IsChallenge(string html) =>
        !html.Contains("DisconSchedule", StringComparison.Ordinal) && HasMarker(html);

    public static bool HasMarker(string text) => Marker().IsMatch(text);

    [GeneratedRegex("incapsula|imperva", RegexOptions.IgnoreCase)]
    private static partial Regex Marker();
}
