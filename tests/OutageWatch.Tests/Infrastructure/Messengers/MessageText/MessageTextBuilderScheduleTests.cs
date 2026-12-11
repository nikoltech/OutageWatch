using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Messengers.MessageText;

public class MessageTextBuilderScheduleTests
{
    private static readonly TimeSpan WinterOffset = TimeSpan.FromHours(2);
    private static readonly TimeSpan SummerOffset = TimeSpan.FromHours(3);
    private static readonly DateOnly DstDay = new(2031, 3, 30);

    // 00:00-15:30 on, 15:30-18:00 off, 18:00-24:00 on
    private static readonly DaySchedule AfternoonOutage = Schedules.Day(
        Schedules.FirstDay,
        (16, HourSlot.Second),
        (17, HourSlot.No),
        (18, HourSlot.No));

    private static readonly DaySchedule TomorrowMorningOutage = Schedules.DayOff(Schedules.SecondDay, 8, 9);

    private const string AfternoonOutageText =
        """
        🔴 Світла немає до 18:00
        Сьогодні, 10 березня
        [p:🟢 00:00 – 15:30 · 15 год 30 хв]
        [c:🔴 15:30 – 18:00 · 2 год 30 хв]
        🟢 18:00 – 24:00 · 6 год
        """;

    [Fact]
    public void Build_CurrentSchedule_WordsStateDaysAndFooter()
    {
        var notification = new Notification.CurrentSchedule(Schedules.SnapshotOf(AfternoonOutage), LocalAt(15, 40));

        var text = Build(notification);

        Assert.Equal(
            $"""
            📅 Графік відключень

            Підчерга 9.9
            {AfternoonOutageText}
            Завтра — ще не опублікований.

            ДТЕК Одеса, оновлено 10 березня о 12:00
            """,
            text);
    }

    [Fact]
    public void Build_ScheduleChanged_TitleHasWeekdayAndDateOfCheck()
    {
        var notification = new Notification.ScheduleChanged(Schedules.SnapshotOf(AfternoonOutage), [], LocalAt(15, 40));

        var text = Build(notification);

        Assert.StartsWith("📅 Графік змінився · понеділок, 10 березня\n", text);
    }

    [Fact]
    public void Build_CheckedAtOnIntervalBoundary_StartingIntervalIsCurrent()
    {
        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage), LocalAt(15, 30)));

        Assert.Contains(AfternoonOutageText, text);
    }

    [Fact]
    public void Build_CheckedAtInLastInterval_SaysUntilEndOfDay()
    {
        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage), LocalAt(20, 0)));

        Assert.Contains("🟢 Світло є до кінця дня\n", text);
        Assert.Contains("[c:🟢 18:00 – 24:00 · 6 год]", text);
    }

    [Fact]
    public void Build_ShortInterval_ShowsMinutesOnly()
    {
        var day = Schedules.Day(Schedules.FirstDay, (1, HourSlot.First), (2, HourSlot.No));

        var text = Build(Current(Schedules.SnapshotOf(day), LocalAt(12, 0)));

        Assert.Contains("[p:🟢 00:30 – 01:00 · 30 хв]", text);
    }

    [Fact]
    public void Build_CheckedAfterMidnightOnYesterdaysSnapshot_MarksWholeDayPastWithoutState()
    {
        var checkedAt = new DateTimeOffset(2031, 3, 11, 0, 30, 0, WinterOffset);

        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage), checkedAt));

        Assert.DoesNotContain("🔴 Світла немає до", text);
        Assert.DoesNotContain("🟢 Світло є до", text);
        Assert.Contains("[p:🔴 15:30 – 18:00 · 2 год 30 хв]", text);
        Assert.Contains("[p:🟢 18:00 – 24:00 · 6 год]", text);
    }

    [Fact]
    public void Build_CheckedAfterMidnightWithTomorrowInSnapshot_TakesStateFromTomorrow()
    {
        var checkedAt = new DateTimeOffset(2031, 3, 11, 8, 30, 0, WinterOffset);
        var snapshot = Schedules.SnapshotOf(AfternoonOutage, TomorrowMorningOutage);

        var text = Build(Current(snapshot, checkedAt));

        Assert.Contains("🔴 Світла немає до 09:00\n", text);
        Assert.Contains("[p:🟢 00:00 – 07:00 · 7 год]", text);
        Assert.Contains("[c:🔴 07:00 – 09:00 · 2 год]", text);
        Assert.Contains("\n🟢 09:00 – 24:00 · 15 год", text);
    }

    [Fact]
    public void Build_DstDay_ConvertsCheckedAtWithTheZoneOffset()
    {
        var day = Schedules.DayOff(DstDay, 5);
        var checkedAt = new DateTimeOffset(2031, 3, 30, 1, 0, 0, TimeSpan.Zero);

        var text = Build(Current(Schedules.SnapshotOf(day), checkedAt));

        Assert.Contains("🔴 Світла немає до 05:00\n", text);
        Assert.Contains("[p:🟢 00:00 – 04:00 · 4 год]", text);
        Assert.Contains("[c:🔴 04:00 – 05:00 · 1 год]", text);
        Assert.Equal(SummerOffset, Zones.Kyiv.GetUtcOffset(checkedAt));
    }

    [Fact]
    public void Build_OneQueue_HasNoListOfAllQueues()
    {
        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage), LocalAt(15, 40)));

        Assert.DoesNotContain("Усі підчерги", text);
    }

    [Fact]
    public void Build_TwoQueues_ShowsBothWithoutListOfAllQueues()
    {
        var text = Build(Current(TwoQueues(), LocalAt(15, 40)));

        Assert.Contains("Підчерга 9.9\n", text);
        Assert.Contains("Підчерга 9.8\n", text);
        Assert.DoesNotContain("Усі підчерги", text);
    }

    [Fact]
    public void Build_ThreeQueues_ShowsFirstTwoAndListsAll()
    {
        var text = Build(Current(ThreeQueues(), LocalAt(15, 40)));

        Assert.Contains("Підчерга 9.9\n", text);
        Assert.Contains("Підчерга 9.8\n", text);
        Assert.DoesNotContain("Підчерга 9.7", text);
        Assert.Contains("Усі підчерги будинку: 9.9, 9.8, 9.7\n", text);
    }

    [Fact]
    public void Build_ChangeOnlyInHiddenQueue_NamesTheQueueWithoutItsSchedule()
    {
        var added = new OutageAdded(Schedules.ThirdQueue, Schedules.FirstDay, Schedules.Off(15.5, 18));
        var notification = new Notification.ScheduleChanged(ThreeQueues(), [added], LocalAt(15, 40));

        var text = Build(notification);

        Assert.Contains("Зміни є також у підчергах: 9.7\n", text);
        Assert.DoesNotContain("🆕", text);
    }

    [Fact]
    public void Build_ChangeInShownQueue_DoesNotListItAsHidden()
    {
        var added = new OutageAdded(Schedules.Queue, Schedules.FirstDay, Schedules.Off(15.5, 18));
        var notification = new Notification.ScheduleChanged(ThreeQueues(), [added], LocalAt(15, 40));

        var text = Build(notification);

        Assert.DoesNotContain("Зміни є також", text);
    }

    [Fact]
    public void Build_AddressOutageWithEnd_ShowsTypeReasonAndEnd()
    {
        var outage = new AddressOutage("Type A", "Reason A", new DateTime(2031, 3, 10, 8, 0, 0), new DateTime(2031, 3, 11, 18, 0, 0));

        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage, addressOutage: outage), LocalAt(15, 40)));

        Assert.StartsWith("📅 Графік відключень\n⚠️ Відключення за адресою: Type A, Reason A, до 18:00 11 березня\n\n", text);
    }

    [Fact]
    public void Build_AddressOutageWithoutEnd_OmitsUntil()
    {
        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage, addressOutage: Schedules.Outage), LocalAt(15, 40)));

        Assert.Contains("\n⚠️ Відключення за адресою: Type A, Reason A\n", text);
    }

    [Fact]
    public void Build_NoAddressOutage_HasNoAddressLine()
    {
        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage), LocalAt(15, 40)));

        Assert.DoesNotContain("Відключення за адресою", text);
    }

    [Fact]
    public void Build_AddressOutageStarted_MarksTheLineNew()
    {
        var change = new AddressOutageChanged(null, Schedules.Outage);
        var snapshot = Schedules.SnapshotOf(AfternoonOutage, addressOutage: Schedules.Outage);

        var text = Build(Changed(snapshot, [change], LocalAt(15, 40)));

        Assert.Contains("\n⚠️ Відключення за адресою: Type A, Reason A 🆕\n", text);
    }

    [Fact]
    public void Build_AddressOutageEnded_SaysItEnded()
    {
        var change = new AddressOutageChanged(Schedules.Outage, null);

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.Contains("\n✅ Відключення за адресою скінчилось\n", text);
        Assert.DoesNotContain("⚠️", text);
    }

    [Fact]
    public void Build_OutageAdded_MarksTheIntervalNew()
    {
        var change = new OutageAdded(Schedules.Queue, Schedules.FirstDay, Schedules.Off(15.5, 18));

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.Contains("[c:🔴 15:30 – 18:00 · 2 год 30 хв] · 🆕", text);
    }

    [Fact]
    public void Build_OutageChanged_ShowsThePreviousInterval()
    {
        var change = new OutageChanged(Schedules.Queue, Schedules.FirstDay, Schedules.Off(15.5, 20), Schedules.Off(15.5, 18));

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.Contains("[c:🔴 15:30 – 18:00 · 2 год 30 хв] · було 15:30 – 20:00", text);
    }

    [Fact]
    public void Build_OutageRemoved_ListsItAfterTheDay()
    {
        var change = new OutageRemoved(Schedules.Queue, Schedules.FirstDay, Schedules.Off(21, 22));

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.Contains("🟢 18:00 – 24:00 · 6 год\n❌ Скасовано: 21:00 – 22:00\n", text);
    }

    [Fact]
    public void Build_ChangeInPastInterval_KeepsItPast()
    {
        var change = new OutageAdded(Schedules.Queue, Schedules.FirstDay, Schedules.Off(15.5, 18));

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(19, 0)));

        Assert.Contains("[p:🔴 15:30 – 18:00 · 2 год 30 хв] · 🆕", text);
    }

    [Fact]
    public void Build_DayPublished_MarksTheDayHeadingNew()
    {
        var change = new DayPublished(Schedules.Queue, Schedules.SecondDay);
        var snapshot = Schedules.SnapshotOf(AfternoonOutage, TomorrowMorningOutage);

        var text = Build(Changed(snapshot, [change], LocalAt(15, 40)));

        Assert.Contains("\nЗавтра, 11 березня · 🆕\n", text);
        Assert.Contains("\nСьогодні, 10 березня\n", text);
    }

    [Fact]
    public void Build_DayWithdrawn_SaysTomorrowIsWithdrawn()
    {
        var change = new DayWithdrawn(Schedules.Queue, Schedules.SecondDay);

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.Contains("\nЗавтра: графік знято\n", text);
        Assert.DoesNotContain("ще не опублікований", text);
    }

    [Fact]
    public void Build_QueueAddedOrRemoved_AddsNoLines()
    {
        var snapshot = Schedules.SnapshotOf(AfternoonOutage);
        var withoutChanges = Build(Changed(snapshot, [], LocalAt(15, 40)));

        var withChanges = Build(Changed(snapshot, [new QueueAdded(Schedules.OtherQueue), new QueueRemoved(Schedules.ThirdQueue)], LocalAt(15, 40)));

        Assert.Equal(withoutChanges, withChanges);
    }

    private static Notification Current(Snapshot snapshot, DateTimeOffset checkedAt) =>
        new Notification.CurrentSchedule(snapshot, checkedAt);

    private static Notification Changed(Snapshot snapshot, IReadOnlyList<ScheduleChange> changes, DateTimeOffset checkedAt) =>
        new Notification.ScheduleChanged(snapshot, changes, checkedAt);

    private static DateTimeOffset LocalAt(int hour, int minute) =>
        new(2031, 3, 10, hour, minute, 0, WinterOffset);

    private static Snapshot TwoQueues() => Schedules.SnapshotOf([
        Schedules.QueueOf(AfternoonOutage),
        Schedules.QueueOf(AfternoonOutage, queue: Schedules.OtherQueue),
    ]);

    private static Snapshot ThreeQueues() => Schedules.SnapshotOf([
        Schedules.QueueOf(AfternoonOutage),
        Schedules.QueueOf(AfternoonOutage, queue: Schedules.OtherQueue),
        Schedules.QueueOf(AfternoonOutage, queue: Schedules.ThirdQueue),
    ]);

    private static string Build(Notification notification) => MessageTextRender.Plain(MessageTextBuilder.Build(notification, Zones.Kyiv));
}
