using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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

        builder.Services.AddOptions<RunOptions>().BindConfiguration(RunOptions.SectionName);
        builder.Services.AddSingleton<CheckRunner>();
        builder.Services
            .AddCore()
            .AddDtek(builder.Configuration)
            .AddTelegram(builder.Configuration)
            .AddState(builder.Configuration);

        return builder.Build();
    }
}
