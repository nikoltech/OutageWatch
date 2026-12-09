using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OutageWatch.Core;
using OutageWatch.Notifier.Infrastructure.Dtek;
using OutageWatch.Notifier.Infrastructure.State;
using OutageWatch.Notifier.Infrastructure.Telegram;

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

        builder.Services.AddOptions<RunOptions>().BindConfiguration(RunOptions.SectionName).ValidateOnStart();
        builder.Services.AddSingleton<IValidateOptions<RunOptions>, RunOptionsValidator>();
        builder.Services.AddSingleton<CheckRunner>();
        builder.Services
            .AddCore()
            .AddDtek(builder.Configuration)
            .AddTelegram(builder.Configuration)
            .AddState(builder.Configuration);

        var host = builder.Build();

        try
        {
            // the host is never started, so ValidateOnStart does not fire on its own
            host.Services.GetRequiredService<IStartupValidator>().Validate();
        }
        catch (InvalidOperationException ex) when (BindingFailure.Match(ex.Message) is { Success: true } match)
        {
            // the binder message quotes the offending value; only the key may reach the log
            throw new OptionsValidationException(string.Empty, typeof(object), [$"{match.Groups[1].Value} has an invalid value"]);
        }

        return host;
    }

    private static readonly Regex BindingFailure = new(@"at '([^']+)' to type '[^']*'\.$", RegexOptions.Compiled);
}
