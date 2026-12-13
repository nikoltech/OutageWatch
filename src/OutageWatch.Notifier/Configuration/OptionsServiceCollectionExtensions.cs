using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace OutageWatch.Notifier.Configuration;

internal static class OptionsServiceCollectionExtensions
{
    // an unparsable value is reported by section name only: the binder's own message quotes the value
    public static OptionsBuilder<TOptions> AddValidatedOptions<TOptions, TValidator>(this IServiceCollection services,
        IConfiguration config,
        string sectionName)
        where TOptions : class
        where TValidator : class, IValidateOptions<TOptions>
    {
        // every module that reads these options registers them; a second Configure would bind the section again
        var isRegistered = services.Any(descriptor =>
            descriptor.ServiceType == typeof(IValidateOptions<TOptions>) && descriptor.ImplementationType == typeof(TValidator));

        if (isRegistered)
            return services.AddOptions<TOptions>();

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<TOptions>, TValidator>());

        var section = config.GetSection(sectionName);
        return services.AddOptions<TOptions>()
            .Configure(options =>
            {
                try
                {
                    section.Bind(options);
                }
                catch (InvalidOperationException)
                {
                    var failure = $"{sectionName} contains a value that cannot be parsed";
                    throw new OptionsValidationException(sectionName, typeof(TOptions), [failure]);
                }
            })
            .ValidateOnStart();
    }
}
