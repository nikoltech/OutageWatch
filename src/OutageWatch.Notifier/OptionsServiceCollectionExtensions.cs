using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace OutageWatch.Notifier;

internal static class OptionsServiceCollectionExtensions
{
    /// <summary>
    /// AddValidatedOptions binds a configuration section and validates it on start;
    /// an unparsable value is reported by section name only, because the binder's own message quotes the value.
    /// </summary>
    public static OptionsBuilder<T> AddValidatedOptions<T>(this IServiceCollection services, IConfiguration config, string sectionName)
        where T : class
    {
        var section = config.GetSection(sectionName);
        return services.AddOptions<T>()
            .Configure(options =>
            {
                try
                {
                    section.Bind(options);
                }
                catch (InvalidOperationException)
                {
                    throw new OptionsValidationException(sectionName, typeof(T), [$"{sectionName} contains a value that cannot be parsed"]);
                }
            })
            .ValidateOnStart();
    }
}
