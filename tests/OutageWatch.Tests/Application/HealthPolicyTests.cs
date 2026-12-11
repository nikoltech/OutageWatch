using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Application;

public class HealthPolicyTests
{
    private static readonly TimeSpan AlertAfter = TimeSpan.FromMinutes(30);
    private static readonly DateTimeOffset Since = new(2031, 3, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = Since.AddHours(2);
    private static readonly SourceResult Ok = new SourceResult.Ok(Schedules.SnapshotOf(Schedules.DayOff(Schedules.FirstDay, 1)));
    private static readonly SourceResult Failed = new SourceResult.Failed("house_missing");
    private static readonly SourceResult Unavailable = new SourceResult.Unavailable("browser_failed");

    private readonly HealthPolicy policy = new(Options.Create(new HealthOptions { AlertAfter = AlertAfter }));

    [Fact]
    public void Decide_OkAfterAlert_ClearsAndAnnouncesRecovery()
    {
        var decision = policy.Decide(Since, alerted: true, Ok, Now);

        Assert.Null(decision.FailingSince);
        Assert.False(decision.Alerted);
        Assert.Equal(new Notification.SourceRecovered(Since, Now), decision.Notification);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Decide_OkWithoutAlert_ClearsQuietly(bool hadFailure)
    {
        var decision = policy.Decide(hadFailure ? Since : null, alerted: false, Ok, Now);

        Assert.Equal(new HealthDecision(null, false, null), decision);
    }

    [Theory]
    [MemberData(nameof(Failures))]
    public void Decide_FailureAlreadyAlerted_ChangesNothing(SourceResult failure)
    {
        var decision = policy.Decide(Since, alerted: true, failure, Now);

        Assert.Equal(new HealthDecision(Since, true, null), decision);
    }

    [Fact]
    public void Decide_FailedFirstTime_AlertsAtOnceFromNow()
    {
        var decision = policy.Decide(null, alerted: false, Failed, Now);

        Assert.Equal(new HealthDecision(Now, true, new Notification.SourceUnavailable(Failed, Now, Now)), decision);
    }

    [Fact]
    public void Decide_FailedAfterTemporaryStreak_AlertsSinceStreakStart()
    {
        var decision = policy.Decide(Since, alerted: false, Failed, Now);

        Assert.Equal(new HealthDecision(Since, true, new Notification.SourceUnavailable(Failed, Since, Now)), decision);
    }

    [Theory]
    [MemberData(nameof(TemporaryFailures))]
    public void Decide_TemporaryFirstTime_WaitsFromNow(SourceResult failure)
    {
        var decision = policy.Decide(null, alerted: false, failure, Now);

        Assert.Equal(new HealthDecision(Now, false, null), decision);
    }

    [Theory]
    [MemberData(nameof(TemporaryFailures))]
    public void Decide_TemporaryJustUnderAlertAfter_Waits(SourceResult failure)
    {
        var decision = policy.Decide(Since, alerted: false, failure, Since + AlertAfter - TimeSpan.FromTicks(1));

        Assert.Equal(new HealthDecision(Since, false, null), decision);
    }

    [Theory]
    [MemberData(nameof(TemporaryFailures))]
    public void Decide_TemporaryExactlyAlertAfter_Alerts(SourceResult failure)
    {
        var now = Since + AlertAfter;

        var decision = policy.Decide(Since, alerted: false, failure, now);

        Assert.Equal(new HealthDecision(Since, true, new Notification.SourceUnavailable(failure, Since, now)), decision);
    }

    public static TheoryData<SourceResult> TemporaryFailures() =>
        [new SourceResult.Blocked(), new SourceResult.ScheduleMissing(), Unavailable];

    public static TheoryData<SourceResult> Failures() =>
        [new SourceResult.Blocked(), new SourceResult.ScheduleMissing(), Unavailable, Failed];
}
