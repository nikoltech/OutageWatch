using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Messengers.Telegram;

public class TelegramNotifierLiveTests
{
    private const string BotTokenKey = "Telegram__BotToken";
    private const string ChatIdKey = "Telegram__ChatId";
    private static readonly DateTimeOffset CheckedAt = new(2031, 3, 10, 15, 40, 0, TimeSpan.FromHours(2));

    // sends three messages into the real chat: the schedule (two shown queues of three, the outage remark, marks, the folded change list, the button), the outage and its end
    [Fact(Explicit = true)]
    [Trait("Telegram", "live")]
    public async Task SendAsync_RealChat_DeliversTheScheduleAndOutageMessages()
    {
        var settings = DotEnv.Read(BotTokenKey, ChatIdKey);
        using var host = NotifierHost.Build(
        [
            "--Dtek:City=made-up",
            "--Dtek:Street=made-up",
            "--Dtek:House=house:1",
            "--Telegram:Enabled=true",
            $"--Telegram:BotToken={settings[BotTokenKey]}",
            $"--Telegram:ChatId={settings[ChatIdKey]}",
            "--Telegram:Resilience:Attempts=1",
        ]);
        var notifier = host.Services.GetRequiredService<INotifier>();

        foreach (var notification in Notifications())
            Assert.True(await notifier.SendAsync(notification, TestContext.Current.CancellationToken));
    }

    private static Notification[] Notifications()
    {
        var today = Schedules.Day(Schedules.FirstDay, (16, HourSlot.Second), (17, HourSlot.No), (18, HourSlot.No));
        var tomorrow = Schedules.DayOff(Schedules.SecondDay, 8, 9);
        var outage = new AddressOutage(
            "2",
            "Стабілізаційне відключення (Згідно графіку погодинних відключень)",
            new DateTime(2031, 3, 10, 8, 0, 0),
            new DateTime(2031, 3, 11, 18, 0, 0));
        var snapshot = Schedules.SnapshotOf(
            [
                Schedules.QueueOf(today, tomorrow),
                Schedules.QueueOf(today, tomorrow, Schedules.OtherQueue),
                Schedules.QueueOf(today, tomorrow, Schedules.ThirdQueue),
            ],
            outage);
        ScheduleChange[] changes =
        [
            new OutageChanged(Schedules.Queue, Schedules.FirstDay, Schedules.Off(15.5, 20), Schedules.Off(15.5, 18)),
            new OutageRemoved(Schedules.Queue, Schedules.FirstDay, Schedules.Off(21, 22)),
            new DayPublished(Schedules.Queue, Schedules.SecondDay),
            new OutageRemoved(Schedules.OtherQueue, Schedules.SecondDay, Schedules.Off(21, 22)),
            new OutageAdded(Schedules.ThirdQueue, Schedules.FirstDay, Schedules.Off(15.5, 18)),
        ];

        return
        [
            new Notification.ScheduleChanged(snapshot, changes, CheckedAt),
            new Notification.UnscheduledOutage(outage, CheckedAt),
            new Notification.UnscheduledOutageEnded(CheckedAt),
        ];
    }
}
