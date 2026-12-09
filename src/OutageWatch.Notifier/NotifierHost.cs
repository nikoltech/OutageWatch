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

        builder.Services.AddValidatedOptions<RunOptions>(builder.Configuration, RunOptions.SectionName);
        builder.Services.AddSingleton<IValidateOptions<RunOptions>, RunOptionsValidator>();
        builder.Services.AddSingleton<CheckRunner>();
        builder.Services.AddAdapterResilience();
        builder.Services
            .AddCore()
            .AddDtek(builder.Configuration)
            .AddTelegram(builder.Configuration)
            .AddState(builder.Configuration);

        var host = builder.Build();

        // the host is never started, so ValidateOnStart does not fire on its own
        host.Services.GetRequiredService<IStartupValidator>().Validate();
        return host;
    }
}
