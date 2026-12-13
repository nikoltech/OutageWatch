using Microsoft.Extensions.Configuration;

namespace OutageWatch.Notifier.Configuration;

internal static class EnabledFlag
{
    private const string EnabledKey = "Enabled";

    // an unparsable flag is reported by the options validation; here it only means "off"
    public static bool IsEnabled(this IConfiguration config, string sectionName) =>
        bool.TryParse(config[$"{sectionName}:{EnabledKey}"], out var enabled) && enabled;
}
