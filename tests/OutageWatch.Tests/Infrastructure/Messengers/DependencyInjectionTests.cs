using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Notifier.Infrastructure.Messengers.Telegram;

namespace OutageWatch.Tests.Infrastructure.Messengers;

public class DependencyInjectionTests
{
    private static readonly string[] DtekArgs = ["--Dtek:City=made-up", "--Dtek:Street=made-up", "--Dtek:House=house:1"];

    [Fact]
    public void AddMessengers_TelegramEnabled_RegistersTelegramNotifier()
    {
        using var host = Build("--Telegram:Enabled=true", "--Telegram:BotToken=123456:made-up", "--Telegram:ChatId=made-up");

        var notifier = host.Services.GetRequiredService<INotifier>();

        Assert.IsType<TelegramNotifier>(notifier);
    }

    [Fact]
    public void AddMessengers_TelegramDisabled_RegistersLogNotifier()
    {
        using var host = Build("--Telegram:Enabled=false");

        var notifier = host.Services.GetRequiredService<INotifier>();

        Assert.Equal("LogNotifier", notifier.GetType().Name);
    }

    [Fact]
    public void AddMessengers_TelegramNotConfigured_RegistersLogNotifier()
    {
        using var host = Build();

        Assert.Equal("LogNotifier", host.Services.GetRequiredService<INotifier>().GetType().Name);
    }

    private static Microsoft.Extensions.Hosting.IHost Build(params string[] args) =>
        NotifierHost.CreateBuilder([.. DtekArgs, .. args]).Build();
}
