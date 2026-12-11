using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OutageWatch.Core;
using OutageWatch.Notifier.Infrastructure;
using OutageWatch.Notifier.Runner;

namespace OutageWatch.Notifier.Hosting;

internal static class NotifierHost
{
    /// <summary>Build creates the host and validates its options before returning it.</summary>
    /// <exception cref="OptionsValidationException">
    /// A setting is missing or invalid; the failures name settings, never their values.
    /// </exception>
    public static IHost Build(string[] args)
    {
        var host = CreateBuilder(args).Build();
        try
        {
            ValidateOptions(host);
        }
        catch
        {
            host.Dispose();
            throw;
        }

        return host;
    }

    public static HostApplicationBuilder CreateBuilder(string[] args)
    {
        // appsettings.json lives next to the binaries, not in the current directory
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,
        });

        // the host enables these checks only in Development
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true,
        }));

        // host-level service: modules take it, the one who assembles them registers it
        builder.Services.AddSingleton(TimeProvider.System);

        builder.Services
            .AddRunner(builder.Configuration)
            .AddCore(builder.Configuration)
            .AddInfrastructure(builder.Configuration);

        return builder;
    }

    private static void ValidateOptions(IHost host)
    {
        try
        {
            // the host is never started, so ValidateOnStart does not fire on its own
            host.Services.GetRequiredService<IStartupValidator>().Validate();
        }
        catch (AggregateException ex) when (ex.InnerExceptions.All(e => e is OptionsValidationException))
        {
            // failures of several sections arrive wrapped; flatten them so every setting name is reported
            var failures = ex.InnerExceptions.Cast<OptionsValidationException>().SelectMany(e => e.Failures);
            throw new OptionsValidationException("Options", typeof(object), failures);
        }
    }
}
