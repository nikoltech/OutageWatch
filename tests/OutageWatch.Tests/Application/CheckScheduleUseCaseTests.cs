using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
using OutageWatch.Tests.TestSupport;
using static OutageWatch.Tests.TestSupport.Schedules;

namespace OutageWatch.Tests.Application;

public class CheckScheduleUseCaseTests
{
    private static readonly TimeSpan AlertAfter = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan BlockedPause = TimeSpan.FromMinutes(30);
    private static readonly DateTimeOffset Start = new(2031, 3, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly Snapshot Current = SnapshotOf(DayOff(FirstDay, 1));
    private static readonly Snapshot Changed = SnapshotOf(DayOff(FirstDay, 2));
    private static readonly Snapshot OnlyUpdatedAt = SnapshotOf(DayOff(FirstDay, 1), updatedAt: UpdatedAt.AddMinutes(5));
    private static readonly SourceResult Unavailable = new SourceResult.Unavailable("browser_failed");
    private static readonly SourceResult Failed = new SourceResult.Failed("house_missing");

    private readonly FakeTimeProvider clock = new(Start);
    private readonly FakeNotifier notifier = new();
    private TimeSpan blockedPause = BlockedPause;

    [Fact]
    public async Task RunAsync_FirstRunOk_SendsCurrentScheduleAndSavesSnapshot()
    {
        var store = new FakeStateStore();

        await RunAsync(new SourceResult.Ok(Current), store);

        Assert.Equal([new Notification.CurrentSchedule(Current, Start)], notifier.Sent);
        Assert.Equal(new CheckState(Current, null, false), Assert.Single(store.Saved));
    }

    [Fact]
    public async Task RunAsync_FirstRunFails_OnlyTracksFailureAndKeepsNoSnapshot()
    {
        var store = new FakeStateStore();

        await RunAsync(Unavailable, store);

        Assert.Empty(notifier.Sent);
        Assert.Equal(new CheckState(null, Start, false), Assert.Single(store.Saved));
    }

    [Fact]
    public async Task RunAsync_OnlyUpdatedAtChanged_SendsAndSavesNothing()
    {
        var store = new FakeStateStore(new CheckState(Current, null, false));

        await RunAsync(new SourceResult.Ok(OnlyUpdatedAt), store);

        Assert.Empty(notifier.Sent);
        Assert.Empty(store.Saved);
    }

    [Fact]
    public async Task RunAsync_ScheduleChanged_SendsChangesAndSavesNewSnapshot()
    {
        var store = new FakeStateStore(new CheckState(Current, null, false));

        await RunAsync(new SourceResult.Ok(Changed), store);

        var sent = Assert.IsType<Notification.ScheduleChanged>(Assert.Single(notifier.Sent));
        Assert.Equal(SnapshotDiff.Compare(Current, Changed), sent.Changes);
        Assert.Equal(new CheckState(Changed, null, false), Assert.Single(store.Saved));
    }

    [Fact]
    public async Task RunAsync_QueueAdded_SendsQueuesChangedBeforeScheduleChanged()
    {
        var withOtherQueue = SnapshotOf([QueueOf(DayOff(FirstDay, 1)), QueueOf(DayOff(FirstDay, 1), queue: OtherQueue)]);
        var store = new FakeStateStore(new CheckState(Current, null, false));

        await RunAsync(new SourceResult.Ok(withOtherQueue), store);

        Assert.Equal(
            [typeof(Notification.QueuesChanged), typeof(Notification.ScheduleChanged)],
            notifier.Sent.Select(notification => notification.GetType()));
        var queues = Assert.IsType<Notification.QueuesChanged>(notifier.Sent[0]);
        Assert.Equal([Queue], queues.Previous);
        Assert.Equal([Queue, OtherQueue], queues.Current);
    }

    [Fact]
    public async Task RunAsync_RecoveryWithChanges_SendsRecoveryFirstAndSavesAfterAll()
    {
        var store = new FakeStateStore(new CheckState(Current, Start.AddHours(-2), Alerted: true));

        await RunAsync(new SourceResult.Ok(Changed), store);

        Assert.Equal(
            [typeof(Notification.SourceRecovered), typeof(Notification.ScheduleChanged)],
            notifier.Sent.Select(notification => notification.GetType()));
        Assert.Equal(new CheckState(Changed, null, false), Assert.Single(store.Saved));
    }

    [Fact]
    public async Task RunAsync_RecoveryWithoutChanges_SendsOnlyRecoveryAndClearsFailure()
    {
        var store = new FakeStateStore(new CheckState(Current, Start.AddHours(-2), Alerted: true));

        await RunAsync(new SourceResult.Ok(Current), store);

        Assert.Equal([new Notification.SourceRecovered(Start.AddHours(-2), Start)], notifier.Sent);
        Assert.Equal(new CheckState(Current, null, false), Assert.Single(store.Saved));
    }

    [Fact]
    public async Task RunAsync_OutageAppears_SendsOnlyUnscheduledOutageAndSavesSnapshot()
    {
        var withOutage = SnapshotOf(DayOff(FirstDay, 1), addressOutage: Outage);
        var store = new FakeStateStore(new CheckState(Current, null, false));

        await RunAsync(new SourceResult.Ok(withOutage), store);

        Assert.Equal([new Notification.UnscheduledOutage(Outage, Start)], notifier.Sent);
        Assert.Equal(new CheckState(withOutage, null, false), Assert.Single(store.Saved));
    }

    [Fact]
    public async Task RunAsync_OutageAppearsWithoutEnd_SendsItWithNoEnd()
    {
        var withOutage = SnapshotOf(DayOff(FirstDay, 1), addressOutage: Outage);
        var store = new FakeStateStore(new CheckState(Current, null, false));

        await RunAsync(new SourceResult.Ok(withOutage), store);

        var sent = Assert.IsType<Notification.UnscheduledOutage>(Assert.Single(notifier.Sent));
        Assert.Null(sent.Outage.End);
    }

    [Fact]
    public async Task RunAsync_OutageUnchanged_SendsNothing()
    {
        var withOutage = SnapshotOf(DayOff(FirstDay, 1), addressOutage: Outage);
        var store = new FakeStateStore(new CheckState(withOutage, null, false));

        await RunAsync(new SourceResult.Ok(withOutage with { UpdatedAt = UpdatedAt.AddMinutes(5) }), store);

        Assert.Empty(notifier.Sent);
        Assert.Empty(store.Saved);
    }

    [Theory]
    [InlineData("Reason B", null)]
    [InlineData("Reason A", 17)]
    public async Task RunAsync_OutageReasonOrEndChanges_SendsUnscheduledOutageAgain(string reason, int? endHour)
    {
        var withOutage = SnapshotOf(DayOff(FirstDay, 1), addressOutage: Outage);
        var changed = Outage with { Reason = reason, End = endHour is { } hour ? new DateTime(2031, 3, 10, hour, 0, 0) : null };
        var store = new FakeStateStore(new CheckState(withOutage, null, false));

        await RunAsync(new SourceResult.Ok(withOutage with { AddressOutage = changed }), store);

        Assert.Equal([new Notification.UnscheduledOutage(changed, Start)], notifier.Sent);
    }

    [Fact]
    public async Task RunAsync_OutageOnlyTypeChanges_SendsNothing()
    {
        var withOutage = SnapshotOf(DayOff(FirstDay, 1), addressOutage: Outage);
        var store = new FakeStateStore(new CheckState(withOutage, null, false));

        await RunAsync(new SourceResult.Ok(withOutage with { AddressOutage = Outage with { Type = "Type B" } }), store);

        Assert.Empty(notifier.Sent);
    }

    [Fact]
    public async Task RunAsync_FirstRunWithOutage_SendsScheduleThenOutage()
    {
        var withOutage = SnapshotOf(DayOff(FirstDay, 1), addressOutage: Outage);

        await RunAsync(new SourceResult.Ok(withOutage), new FakeStateStore());

        Assert.Equal(
            [new Notification.CurrentSchedule(withOutage, Start), new Notification.UnscheduledOutage(Outage, Start)],
            notifier.Sent);
    }

    [Fact]
    public async Task RunAsync_ScheduleChangesDuringOutage_SendsScheduleChangedWithoutTheOutageChange()
    {
        var before = SnapshotOf(DayOff(FirstDay, 1), addressOutage: Outage);
        var after = SnapshotOf(DayOff(FirstDay, 2), addressOutage: Outage);
        var store = new FakeStateStore(new CheckState(before, null, false));

        await RunAsync(new SourceResult.Ok(after), store);

        var sent = Assert.IsType<Notification.ScheduleChanged>(Assert.Single(notifier.Sent));
        Assert.Equal(SnapshotDiff.Compare(Current, Changed), sent.Changes);
    }

    [Fact]
    public async Task RunAsync_OutageAndScheduleChangeTogether_SendsOutageBeforeSchedule()
    {
        var after = SnapshotOf(DayOff(FirstDay, 2), addressOutage: Outage);
        var store = new FakeStateStore(new CheckState(Current, null, false));

        await RunAsync(new SourceResult.Ok(after), store);

        Assert.Equal(
            [typeof(Notification.UnscheduledOutage), typeof(Notification.ScheduleChanged)],
            notifier.Sent.Select(sent => sent.GetType()));
    }

    [Fact]
    public async Task RunAsync_OutageSendFails_KeepsStateAndSendsAgainNextRun()
    {
        var withOutage = SnapshotOf(DayOff(FirstDay, 1), addressOutage: Outage);
        var store = new FakeStateStore(new CheckState(Current, null, false));
        notifier.FailOn = 1;

        await RunAsync(new SourceResult.Ok(withOutage), store);

        Assert.Empty(store.Saved);

        notifier.FailOn = 0;
        await RunAsync(new SourceResult.Ok(withOutage), store);

        Assert.Equal(2, notifier.Sent.Count);
        Assert.All(notifier.Sent, sent => Assert.IsType<Notification.UnscheduledOutage>(sent));
    }

    [Fact]
    public async Task RunAsync_OutageDisappears_SendsEndedOnceThenNothing()
    {
        var withOutage = SnapshotOf(DayOff(FirstDay, 1), addressOutage: Outage);
        var store = new FakeStateStore(new CheckState(withOutage, null, false));

        await RunAsync(new SourceResult.Ok(Current), store);
        var afterFirst = notifier.Sent.Count;
        await RunAsync(new SourceResult.Ok(Current), store);

        Assert.Equal([new Notification.UnscheduledOutageEnded(Start)], notifier.Sent);
        Assert.Equal(1, afterFirst);
    }

    [Fact]
    public async Task RunAsync_SourceFailsDuringOutage_IsNotTheEndOfTheOutage()
    {
        var withOutage = SnapshotOf(DayOff(FirstDay, 1), addressOutage: Outage);
        var store = new FakeStateStore(new CheckState(withOutage, null, false));

        await RunAsync(Unavailable, store);

        Assert.DoesNotContain(notifier.Sent, sent => sent is Notification.UnscheduledOutageEnded);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task RunAsync_SendFails_StopsSendingAndKeepsState(int failingSend)
    {
        notifier.FailOn = failingSend;
        var store = new FakeStateStore(new CheckState(Current, Start.AddHours(-2), Alerted: true));

        await RunAsync(new SourceResult.Ok(Changed), store);

        Assert.Equal(failingSend, notifier.Sent.Count);
        Assert.Empty(store.Saved);
    }

    [Fact]
    public async Task RunAsync_TemporaryFailureBecomesFailedBeforeAlert_AlertsAtOnceSinceFirstFailure()
    {
        var firstFailure = Start.AddMinutes(-5);
        var store = new FakeStateStore(new CheckState(Current, firstFailure, Alerted: false));

        await RunAsync(Failed, store);

        Assert.Equal([new Notification.SourceUnavailable(Failed, firstFailure, Start)], notifier.Sent);
        Assert.Equal(new CheckState(Current, firstFailure, true), Assert.Single(store.Saved));
    }

    [Fact]
    public async Task RunAsync_FailureKindChangesAfterAlert_SendsAndSavesNothing()
    {
        var store = new FakeStateStore(new CheckState(Current, Start.AddHours(-1), Alerted: true));

        await RunAsync(Failed, store);

        Assert.Empty(notifier.Sent);
        Assert.Empty(store.Saved);
    }

    [Fact]
    public async Task RunAsync_FailureLastsFromEveningToFirstMorningRun_AlertsAtOnce()
    {
        var lastEveningRun = Start.AddHours(-13).AddMinutes(-5);
        var store = new FakeStateStore(new CheckState(Current, lastEveningRun, Alerted: false));

        await RunAsync(Unavailable, store);

        Assert.Equal([new Notification.SourceUnavailable(Unavailable, lastEveningRun, Start)], notifier.Sent);
    }

    [Fact]
    public async Task RunAsync_TemporaryFailureUnderAlertAfter_SavesStreakWithoutAlert()
    {
        var store = new FakeStateStore(new CheckState(Current, Start - AlertAfter + TimeSpan.FromTicks(1), Alerted: false));

        await RunAsync(Unavailable, store);

        Assert.Empty(notifier.Sent);
        Assert.Empty(store.Saved);
    }

    [Fact]
    public async Task RunAsync_StoredSnapshotDaysOld_ComparesNormallyWithoutPastDaysAsChanges()
    {
        var old = SnapshotOf(DayOff(FirstDay.AddDays(-3), 1));
        var today = SnapshotOf(DayOff(FirstDay, 1));
        var store = new FakeStateStore(new CheckState(old, null, false));

        await RunAsync(new SourceResult.Ok(today), store);

        var sent = Assert.IsType<Notification.ScheduleChanged>(Assert.Single(notifier.Sent));
        Assert.DoesNotContain(sent.Changes, change => change is DayWithdrawn);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RunAsync_StoreThrows_PropagatesAndSendsNothingMore(bool onLoad)
    {
        var store = new FakeStateStore(new CheckState(Current, null, false));
        var failure = new InvalidOperationException();

        if (onLoad)
            store.LoadThrows = failure;
        else
            store.SaveThrows = failure;

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(new SourceResult.Ok(Changed), store));

        Assert.Same(failure, thrown);
        Assert.Equal(onLoad ? 0 : 1, notifier.Sent.Count);
    }

    [Fact]
    public async Task RunAsync_CancelledMidScenario_DoesNotSaveState()
    {
        var store = new FakeStateStore(new CheckState(Current, null, false));
        var source = new FakeScheduleSource(new SourceResult.Ok(Changed)) { Throws = new OperationCanceledException() };

        await Assert.ThrowsAsync<OperationCanceledException>(() => CreateUseCase(source, store).RunAsync(CancellationToken.None));

        Assert.Empty(store.Saved);
    }

    [Fact]
    public async Task RunAsync_Blocked_SavesBlockedAtNow()
    {
        var store = new FakeStateStore();

        await RunAsync(new SourceResult.Blocked(), store);

        Assert.Equal(new CheckState(null, Start, false, Start), Assert.Single(store.Saved));
    }

    [Fact]
    public async Task RunAsync_InsideBlockedPause_SkipsSourceAndKeepsState()
    {
        var store = new FakeStateStore(new CheckState(Current, Start.AddMinutes(-10), false, Start.AddMinutes(-5)));
        var source = new FakeScheduleSource(new SourceResult.Ok(Changed));

        await CreateUseCase(source, store).RunAsync(CancellationToken.None);

        Assert.Equal(0, source.Calls);
        Assert.Empty(notifier.Sent);
        Assert.Empty(store.Saved);
    }

    [Fact]
    public async Task RunAsync_ExactlyAtBlockedPauseEnd_CallsSource()
    {
        var store = new FakeStateStore(new CheckState(Current, Start - BlockedPause, false, Start - BlockedPause));
        var source = new FakeScheduleSource(new SourceResult.Ok(Current));

        await CreateUseCase(source, store).RunAsync(CancellationToken.None);

        Assert.Equal(1, source.Calls);
    }

    [Fact]
    public async Task RunAsync_OkAfterBlockedPause_ClearsBlockedAtAndSendsRecovery()
    {
        var failingSince = Start.AddHours(-2);
        var store = new FakeStateStore(new CheckState(Current, failingSince, Alerted: true, BlockedAt: Start - BlockedPause));

        await RunAsync(new SourceResult.Ok(Current), store);

        Assert.Equal([new Notification.SourceRecovered(failingSince, Start)], notifier.Sent);
        Assert.Equal(new CheckState(Current, null, false), Assert.Single(store.Saved));
    }

    [Fact]
    public async Task RunAsync_BlockedAgainAfterPause_UpdatesBlockedAtAndAlertsFromFirstFailure()
    {
        var firstFailure = Start.AddMinutes(-35);
        var store = new FakeStateStore(new CheckState(Current, firstFailure, Alerted: false, BlockedAt: Start - BlockedPause));

        await RunAsync(new SourceResult.Blocked(), store);

        Assert.Equal([new Notification.SourceUnavailable(new SourceResult.Blocked(), firstFailure, Start)], notifier.Sent);
        Assert.Equal(new CheckState(Current, firstFailure, true, Start), Assert.Single(store.Saved));
    }

    [Fact]
    public async Task RunAsync_BlockedPauseZero_NeverPauses()
    {
        blockedPause = TimeSpan.Zero;
        var store = new FakeStateStore(new CheckState(Current, Start, false, Start));
        var source = new FakeScheduleSource(new SourceResult.Ok(Current));

        await CreateUseCase(source, store).RunAsync(CancellationToken.None);

        Assert.Equal(1, source.Calls);
    }

    [Theory]
    [MemberData(nameof(NotBlockedResults))]
    public async Task RunAsync_ResultOtherThanBlocked_DoesNotSetBlockedAt(SourceResult result)
    {
        var store = new FakeStateStore();

        await RunAsync(result, store);

        Assert.Null(Assert.Single(store.Saved).BlockedAt);
    }

    public static TheoryData<SourceResult> NotBlockedResults() => new()
    {
        new SourceResult.ScheduleMissing(),
        Unavailable,
        Failed,
    };

    private Task RunAsync(SourceResult result, FakeStateStore store) =>
        CreateUseCase(new FakeScheduleSource(result), store).RunAsync(CancellationToken.None);

    private CheckScheduleUseCase CreateUseCase(FakeScheduleSource source, FakeStateStore store) => new(
        source,
        store,
        notifier,
        new HealthPolicy(Options.Create(new HealthOptions { AlertAfter = AlertAfter })),
        Options.Create(new HealthOptions { AlertAfter = AlertAfter, BlockedPause = blockedPause }),
        clock,
        NullLogger<CheckScheduleUseCase>.Instance);
}
