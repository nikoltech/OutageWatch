using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OutageWatch.Core;
using OutageWatch.Notifier.Infrastructure;

namespace OutageWatch.Notifier;

public static class NotifierHost
{
    public static IHost Build(string[] args)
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

        builder.Services.AddValidatedOptions<RunOptions>(builder.Configuration, RunOptions.SectionName);
        builder.Services.AddSingleton<IValidateOptions<RunOptions>, RunOptionsValidator>();
        builder.Services.AddScoped<CheckRunner>();
        builder.Services
            .AddCore()
            .AddInfrastructure(builder.Configuration);

        var host = builder.Build();
        ValidateOptions(host);
        return host;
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
