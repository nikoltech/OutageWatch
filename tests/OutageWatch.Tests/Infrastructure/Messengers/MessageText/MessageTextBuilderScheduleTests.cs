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

    // 07:00-09:00 off
    private static readonly DaySchedule TomorrowMorningOutage = Schedules.DayOff(Schedules.SecondDay, 8, 9);

    private static readonly Interval Afternoon = Schedules.Off(15.5, 18);

    [Fact]
    public void Build_CurrentScheduleOneQueue_StartsWithTheQueueHeadingWithItsState()
    {
        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage), LocalAt(15, 40)));

        Assert.Equal(
            """
            [h:Підчерга 9.9 · 🔴 світла немає до 18:00]

            [h:Сьогодні], 10 березня
            🟢 [p:00:00 – 15:30 · 15 год 30 хв]
            🔴 [c:15:30 – 18:00 · 2 год 30 хв]
            🟢 18:00 – 24:00 · 6 год

            Завтра — ще не опублікований.

            [m:ДТЕК Одеса, оновлено 10 березня о 12:00]
            """.ReplaceLineEndings("\n"),
            text);
    }

    [Fact]
    public void Build_CheckedAtOnIntervalBoundary_StartingIntervalIsCurrent()
    {
        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage), LocalAt(15, 30)));

        Assert.Contains("🟢 [p:00:00 – 15:30 · 15 год 30 хв]\n🔴 [c:15:30 – 18:00 · 2 год 30 хв]", text);
    }

    [Fact]
    public void Build_CheckedAtInLastInterval_SaysUntilEndOfDay()
    {
        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage), LocalAt(20, 0)));

        Assert.StartsWith("[h:Підчерга 9.9 · 🟢 світло є до кінця дня]\n", text);
        Assert.Contains("🟢 [c:18:00 – 24:00 · 6 год]", text);
    }

    [Fact]
    public void Build_ShortInterval_ShowsMinutesOnly()
    {
        var day = Schedules.Day(Schedules.FirstDay, (1, HourSlot.First), (2, HourSlot.No));

        var text = Build(Current(Schedules.SnapshotOf(day), LocalAt(12, 0)));

        Assert.Contains("🟢 [p:00:30 – 01:00 · 30 хв]", text);
    }

    [Fact]
    public void Build_CheckedAfterMidnightOnYesterdaysSnapshot_MarksWholeDayPastWithoutState()
    {
        var checkedAt = new DateTimeOffset(2031, 3, 11, 0, 30, 0, WinterOffset);

        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage), checkedAt));

        Assert.StartsWith("[h:Підчерга 9.9]\n\n", text);
        Assert.Contains("[h:понеділок], 10 березня", text);
        Assert.Contains("🔴 [p:15:30 – 18:00 · 2 год 30 хв]", text);
        Assert.Contains("🟢 [p:18:00 – 24:00 · 6 год]", text);
        Assert.DoesNotContain("світла немає", text);
        Assert.DoesNotContain("світло є", text);
    }

    [Fact]
    public void Build_CheckedAfterMidnightWithTomorrowInSnapshot_TakesStateAndHeadingsFromTheNewDay()
    {
        var checkedAt = new DateTimeOffset(2031, 3, 11, 8, 30, 0, WinterOffset);
        var snapshot = Schedules.SnapshotOf(AfternoonOutage, TomorrowMorningOutage);

        var text = Build(Current(snapshot, checkedAt));

        Assert.StartsWith("[h:Підчерга 9.9 · 🔴 світла немає до 09:00]\n", text);
        Assert.Contains("[h:понеділок], 10 березня", text);
        Assert.Contains("[h:Сьогодні], 11 березня\n🟢 [p:00:00 – 07:00 · 7 год]\n🔴 [c:07:00 – 09:00 · 2 год]\n🟢 09:00 – 24:00 · 15 год", text);
    }

    [Fact]
    public void Build_DstDay_ConvertsCheckedAtWithTheZoneOffset()
    {
        var day = Schedules.DayOff(DstDay, 5);
        var checkedAt = new DateTimeOffset(2031, 3, 30, 1, 0, 0, TimeSpan.Zero);

        var text = Build(Current(Schedules.SnapshotOf(day), checkedAt));

        Assert.StartsWith("[h:Підчерга 9.9 · 🔴 світла немає до 05:00]\n", text);
        Assert.Contains("🟢 [p:00:00 – 04:00 · 4 год]", text);
        Assert.Contains("🔴 [c:04:00 – 05:00 · 1 год]", text);
        Assert.Equal(SummerOffset, Zones.Kyiv.GetUtcOffset(checkedAt));
    }

    [Fact]
    public void Build_TwoQueues_PutsTheStateInEachHeadingWithoutListOfAllQueues()
    {
        var text = Build(Current(TwoQueues(), LocalAt(15, 40)));

        Assert.StartsWith("[h:Підчерга 9.9 · 🔴 світла немає до 18:00]\n", text);
        Assert.Contains("[h:Підчерга 9.8 · 🔴 світла немає до 18:00]\n", text);
        Assert.DoesNotContain("Усі підчерги", text);
    }

    [Fact]
    public void Build_ThreeQueues_ShowsFirstTwoAndListsAllBeforeFooter()
    {
        var text = Build(Current(ThreeQueues(), LocalAt(15, 40)));

        Assert.Contains("[h:Підчерга 9.8", text);
        Assert.DoesNotContain("Підчерга 9.7", text);
        Assert.EndsWith("\n\nУсі підчерги будинку: 9.9, 9.8, 9.7\n[m:ДТЕК Одеса, оновлено 10 березня о 12:00]", text);
    }

    [Fact]
    public void Build_ThreeQueuesWithAddressOutage_PutsItBetweenTheLastShownQueueAndTheListOfAllQueues()
    {
        var snapshot = ThreeQueues() with { AddressOutage = Schedules.Outage };

        var text = Build(Current(snapshot, LocalAt(15, 40)));

        Assert.Contains("Завтра — ще не опублікований.\n\nReason A\n\nУсі підчерги будинку: 9.9, 9.8, 9.7", text);
    }

    [Fact]
    public void Build_OneQueue_HasNoListOfAllQueues()
    {
        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage), LocalAt(15, 40)));

        Assert.DoesNotContain("Усі підчерги", text);
    }

    [Fact]
    public void Build_QueuesAreNotComparedWithEachOther()
    {
        var other = Schedules.Day(Schedules.FirstDay, (10, HourSlot.No));
        var snapshot = Schedules.SnapshotOf([Schedules.QueueOf(AfternoonOutage), Schedules.QueueOf(other, queue: Schedules.OtherQueue)]);

        var text = Build(Current(snapshot, LocalAt(15, 40)));

        Assert.Contains("[h:Підчерга 9.9 · 🔴 світла немає до 18:00]", text);
        Assert.Contains("[h:Підчерга 9.8 · 🟢 світло є до кінця дня]", text);
        Assert.DoesNotContain("┃", text);
    }

    [Fact]
    public void Build_ChangeOnlyInHiddenQueue_NamesTheQueueOnlyInTheList()
    {
        var change = new OutageAdded(Schedules.ThirdQueue, Schedules.FirstDay, Afternoon);

        var text = Build(Changed(ThreeQueues(), [change], LocalAt(15, 40)));

        Assert.Contains("\n┃ • Підчерга 9.7: є зміни", text);
        Assert.DoesNotContain("❗", text);
    }

    [Fact]
    public void Build_SeveralChangesInHiddenQueue_NameItOnce()
    {
        ScheduleChange[] changes =
        [
            new OutageAdded(Schedules.ThirdQueue, Schedules.FirstDay, Afternoon),
            new OutageRemoved(Schedules.ThirdQueue, Schedules.FirstDay, Schedules.Off(21, 22)),
        ];

        var text = Build(Changed(ThreeQueues(), changes, LocalAt(15, 40)));

        Assert.Single(text.Split('\n'), line => line.Contains("Підчерга 9.7: є зміни"));
    }

    [Fact]
    public void Build_AddressOutageWithEnd_ShowsReasonThenEndInOneLineWithoutType()
    {
        var outage = new AddressOutage("Type A", "Reason A", new DateTime(2031, 3, 10, 8, 0, 0), new DateTime(2031, 3, 11, 18, 0, 0));

        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage, addressOutage: outage), LocalAt(15, 40)));

        Assert.Contains("\n\nЗавтра — ще не опублікований.\n\nReason A · до 18:00 11 березня\n\n[m:ДТЕК Одеса", text);
        Assert.DoesNotContain("Type A", text);
    }

    [Fact]
    public void Build_AddressOutageWithoutEnd_ShowsOnlyTheReason()
    {
        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage, addressOutage: Schedules.Outage), LocalAt(15, 40)));

        Assert.Contains("\n\nЗавтра — ще не опублікований.\n\nReason A\n\n[m:ДТЕК Одеса", text);
    }

    [Fact]
    public void Build_TwoQueues_ShowsTheAddressOutageOnceAfterTheLastQueue()
    {
        var snapshot = Schedules.SnapshotOf(
            [Schedules.QueueOf(AfternoonOutage), Schedules.QueueOf(AfternoonOutage, queue: Schedules.OtherQueue)],
            Schedules.Outage);

        var text = Build(Current(snapshot, LocalAt(15, 40)));

        Assert.Single(text.Split('\n'), line => line == "Reason A");
        Assert.EndsWith("Завтра — ще не опублікований.\n\nReason A\n\n[m:ДТЕК Одеса, оновлено 10 березня о 12:00]", text);
    }

    [Fact]
    public void Build_NoAddressOutage_HasNoAddressLine()
    {
        var text = Build(Current(Schedules.SnapshotOf(AfternoonOutage), LocalAt(15, 40)));

        Assert.EndsWith("Завтра — ще не опублікований.\n\n[m:ДТЕК Одеса, оновлено 10 березня о 12:00]", text);
        Assert.DoesNotContain("Відключення за адресою", text);
    }

    [Fact]
    public void Build_AddressOutageStarted_ListsItWithoutMarkingTheLine()
    {
        var snapshot = Schedules.SnapshotOf(AfternoonOutage, addressOutage: Schedules.Outage);

        var text = Build(Changed(snapshot, [new AddressOutageChanged(null, Schedules.Outage)], LocalAt(15, 40)));

        Assert.Contains("\n\nReason A\n\n┃", text);
        Assert.DoesNotContain("❗", text);
        Assert.Contains("\n┃ • Відключення за адресою: нове", text);
    }

    [Fact]
    public void Build_AddressOutageChanged_ListsItWithoutMarkingTheLine()
    {
        var snapshot = Schedules.SnapshotOf(AfternoonOutage, addressOutage: Schedules.Outage);
        var previous = Schedules.Outage with { Reason = "Reason B" };

        var text = Build(Changed(snapshot, [new AddressOutageChanged(previous, Schedules.Outage)], LocalAt(15, 40)));

        Assert.Contains("\n\nReason A\n\n┃", text);
        Assert.DoesNotContain("❗", text);
        Assert.Contains("\n┃ • Відключення за адресою: змінилося", text);
    }

    [Fact]
    public void Build_AddressOutageEnded_HasNoLineButIsListed()
    {
        var change = new AddressOutageChanged(Schedules.Outage, null);

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.DoesNotContain("Reason A", text);
        Assert.DoesNotContain("❗", text);
        Assert.Contains("\n┃ • Відключення за адресою: скінчилося", text);
    }

    [Fact]
    public void Build_OutageAdded_MarksTheIntervalAndListsIt()
    {
        var change = new OutageAdded(Schedules.Queue, Schedules.FirstDay, Afternoon);

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.Contains("🔴 [c:15:30 – 18:00 · 2 год 30 хв] · ❗нове\n", text);
        Assert.Contains("\n┃ • Сьогодні: нове відключення 15:30 – 18:00", text);
    }

    [Fact]
    public void Build_OutageChanged_MarksTheIntervalWithThePreviousOne()
    {
        var change = new OutageChanged(Schedules.Queue, Schedules.FirstDay, Schedules.Off(15.5, 20), Afternoon);

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.Contains("🔴 [c:15:30 – 18:00 · 2 год 30 хв] · ❗було 15:30 – 20:00\n", text);
    }

    [Theory]
    [InlineData(15.5, 20, "відключення до 18:00 замість 20:00")]
    [InlineData(14, 18, "відключення з 15:30 замість 14:00")]
    [InlineData(14, 20, "відключення 15:30 – 18:00 замість 14:00 – 20:00")]
    public void Build_OutageChanged_ListsHowTheBoundariesMoved(double previousStart, double previousEnd, string expected)
    {
        var change = new OutageChanged(Schedules.Queue, Schedules.FirstDay, Schedules.Off(previousStart, previousEnd), Afternoon);

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.Contains($"\n┃ • Сьогодні: {expected}", text);
    }

    [Fact]
    public void Build_OutageRemoved_IsOnlyInTheList()
    {
        var change = new OutageRemoved(Schedules.Queue, Schedules.FirstDay, Schedules.Off(21, 22));

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.Contains("\n┃ • Сьогодні: скасовано 21:00 – 22:00", text);
        Assert.DoesNotContain("❗", text);
        Assert.DoesNotContain("21:00", text.Split("┃")[0]);
    }

    [Fact]
    public void Build_ChangeInPastInterval_KeepsItPastAndMarked()
    {
        var change = new OutageAdded(Schedules.Queue, Schedules.FirstDay, Afternoon);

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(19, 0)));

        Assert.Contains("🔴 [p:15:30 – 18:00 · 2 год 30 хв] · ❗нове", text);
    }

    [Fact]
    public void Build_DayPublished_MarksTheDayHeadingAndListsItsOutages()
    {
        var change = new DayPublished(Schedules.Queue, Schedules.SecondDay);
        var snapshot = Schedules.SnapshotOf(AfternoonOutage, TomorrowMorningOutage);

        var text = Build(Changed(snapshot, [change], LocalAt(15, 40)));

        Assert.Contains("[h:Завтра], 11 березня · ❗опубліковано\n", text);
        Assert.Contains("[h:Сьогодні], 10 березня\n", text);
        Assert.Contains("\n┃ • Завтра опубліковано: відключення 07:00 – 09:00", text);
    }

    [Fact]
    public void Build_DayPublishedWithoutOutages_SaysSo()
    {
        var change = new DayPublished(Schedules.Queue, Schedules.SecondDay);
        var snapshot = Schedules.SnapshotOf(AfternoonOutage, Schedules.Day(Schedules.SecondDay));

        var text = Build(Changed(snapshot, [change], LocalAt(15, 40)));

        Assert.Contains("\n┃ • Завтра опубліковано: без відключень", text);
    }

    [Fact]
    public void Build_DayWithdrawn_IsOnlyInTheList()
    {
        var change = new DayWithdrawn(Schedules.Queue, Schedules.SecondDay);

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.Contains("\n┃ • Завтра: графік знято", text);
        Assert.Contains("\nЗавтра — ще не опублікований.\n", text);
        Assert.DoesNotContain("❗", text);
    }

    [Fact]
    public void Build_ChangeOnAnotherDay_NamesTheDayByWeekdayAndDate()
    {
        var change = new OutageRemoved(Schedules.Queue, Schedules.ThirdDay, Schedules.Off(21, 22));

        var text = Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)));

        Assert.Contains("\n┃ • середа, 12 березня: скасовано 21:00 – 22:00", text);
    }

    [Fact]
    public void Build_TwoQueuesShown_PrefixesQueueLinesWithTheQueueButNotTheAddressLine()
    {
        ScheduleChange[] changes =
        [
            new OutageChanged(Schedules.Queue, Schedules.FirstDay, Schedules.Off(15.5, 20), Afternoon),
            new OutageRemoved(Schedules.OtherQueue, Schedules.SecondDay, Schedules.Off(21, 22)),
            new DayPublished(Schedules.Queue, Schedules.SecondDay),
            new AddressOutageChanged(Schedules.Outage, null),
        ];
        var snapshot = Schedules.SnapshotOf([
            Schedules.QueueOf(AfternoonOutage, TomorrowMorningOutage),
            Schedules.QueueOf(AfternoonOutage, TomorrowMorningOutage, Schedules.OtherQueue),
        ]);

        var text = Build(Changed(snapshot, changes, LocalAt(15, 40)));

        Assert.Contains("\n┃ • 9.9, сьогодні: відключення до 18:00 замість 20:00", text);
        Assert.Contains("\n┃ • 9.8, завтра: скасовано 21:00 – 22:00", text);
        Assert.Contains("\n┃ • 9.9, завтра опубліковано: відключення 07:00 – 09:00", text);
        Assert.Contains("\n┃ • Відключення за адресою: скінчилося", text);
    }

    [Fact]
    public void Build_ChangesAreListedInTheOrderOfTheDiffWithHiddenQueuesLast()
    {
        ScheduleChange[] changes =
        [
            new OutageAdded(Schedules.ThirdQueue, Schedules.FirstDay, Afternoon),
            new OutageRemoved(Schedules.Queue, Schedules.FirstDay, Schedules.Off(21, 22)),
        ];

        var text = Build(Changed(ThreeQueues(), changes, LocalAt(15, 40)));

        Assert.Contains("┃ • 9.9, сьогодні: скасовано 21:00 – 22:00\n┃ • Підчерга 9.7: є зміни", text);
    }

    [Fact]
    public void Build_QueueAddedOrRemoved_AddsNoLinesAndNoList()
    {
        var snapshot = Schedules.SnapshotOf(AfternoonOutage);

        var withChanges = Build(Changed(snapshot, [new QueueAdded(Schedules.OtherQueue), new QueueRemoved(Schedules.ThirdQueue)], LocalAt(15, 40)));

        Assert.Equal(Build(Changed(snapshot, [], LocalAt(15, 40))), withChanges);
        Assert.DoesNotContain("┃", withChanges);
    }

    [Fact]
    public void Build_CurrentSchedule_HasNoCollapsibleBlockAndNoMarks()
    {
        var text = MessageTextBuilder.Build(Current(Schedules.SnapshotOf(AfternoonOutage), LocalAt(15, 40)), Zones.Kyiv);

        Assert.DoesNotContain(text.Blocks, block => block.Collapsible);
    }

    [Fact]
    public void Build_ScheduleChangedWithChanges_HasOneCollapsibleBlockBeforeTheFooter()
    {
        var change = new OutageRemoved(Schedules.Queue, Schedules.FirstDay, Schedules.Off(21, 22));

        var text = MessageTextBuilder.Build(Changed(Schedules.SnapshotOf(AfternoonOutage), [change], LocalAt(15, 40)), Zones.Kyiv);

        var collapsible = Assert.Single(text.Blocks, block => block.Collapsible);
        Assert.Same(collapsible, text.Blocks[^2]);
        Assert.Equal(SpanRole.Heading, collapsible.Lines[0].Spans[0].Role);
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
