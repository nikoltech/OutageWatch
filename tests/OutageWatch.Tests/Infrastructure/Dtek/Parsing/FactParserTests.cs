using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Infrastructure.Dtek;
using OutageWatch.Notifier.Infrastructure.Dtek.Parsing;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Dtek.Parsing;

public class FactParserTests
{
    private const string QueueName = "GPV9.1";
    private const string OtherQueueName = "GPV9.2";
    private const long TodayKey = 1930000000;
    private const long TomorrowKey = TodayKey + 86400;

    // Kyiv clocks go forward on 2027-03-28, so that day has 23 hours
    private const long ShortDayKey = 1806184800;
    private const long AfterShortDayKey = 1806270000;

    private static readonly QueueId Queue = new(QueueName);
    private static readonly QueueId OtherQueue = new(OtherQueueName);

    [Fact]
    public void Parse_RealFixture_ReturnsQueuesInGivenOrderWithTodayOnly()
    {
        var first = new QueueId("GPV2.1");
        var second = new QueueId("GPV1.1");

        var result = FactParser.Parse(DtekFiles.ReadFact(), [first, second], Zones.Kyiv);

        var fact = Assert.IsType<Parsed<FactData>.Success>(result).Value;
        Assert.Equal([first, second], fact.Queues.Select(queue => queue.Queue));
        Assert.All(fact.Queues, queue => Assert.Equal(new DateOnly(2026, 12, 9), queue.Today.Date));
        Assert.All(fact.Queues, queue => Assert.Null(queue.Tomorrow));
        Assert.Equal(new DateTime(2026, 12, 9, 14, 53, 0), fact.UpdatedAt);
    }

    [Fact]
    public void Parse_RealFixture_ReadsHourSlots()
    {
        var result = FactParser.Parse(DtekFiles.ReadFact(), [new QueueId("GPV1.1")], Zones.Kyiv);

        var today = Assert.IsType<Parsed<FactData>.Success>(result).Value.Queues[0].Today;
        Assert.Contains(new Interval(TimeSpan.FromHours(14), TimeSpan.FromHours(18), PowerState.Off), today.Intervals);
    }

    [Fact]
    public void Parse_TomorrowPublished_EveryQueueGetsTomorrow()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey, TomorrowKey], [QueueName, OtherQueueName]);

        var result = FactParser.Parse(fact.ToJsonString(), [Queue, OtherQueue], Zones.Kyiv);

        var queues = Assert.IsType<Parsed<FactData>.Success>(result).Value.Queues;
        Assert.All(queues, queue => Assert.Equal(queue.Today.Date.AddDays(1), queue.Tomorrow?.Date));
    }

    [Fact]
    public void Parse_OtherDaysPresent_TakesOnlyTodayAndTomorrow()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey - 86400, TodayKey, TomorrowKey, TomorrowKey + 86400], [QueueName]);

        var result = FactParser.Parse(fact.ToJsonString(), [Queue], Zones.Kyiv);

        var schedule = Assert.Single(Assert.IsType<Parsed<FactData>.Success>(result).Value.Queues);
        Assert.Equal(schedule.Today.Date.AddDays(1), schedule.Tomorrow?.Date);
    }

    [Fact]
    public void Parse_DayAfterClockChange_FindsTomorrowByKyivDate()
    {
        var fact = DtekFiles.Fact(ShortDayKey, [ShortDayKey, AfterShortDayKey], [QueueName]);

        var result = FactParser.Parse(fact.ToJsonString(), [Queue], Zones.Kyiv);

        var schedule = Assert.Single(Assert.IsType<Parsed<FactData>.Success>(result).Value.Queues);
        Assert.Equal(new DateOnly(2027, 3, 28), schedule.Today.Date);
        Assert.Equal(new DateOnly(2027, 3, 29), schedule.Tomorrow?.Date);
    }

    [Fact]
    public void Parse_QueueNotInFact_FailsWithQueueMissing()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey], [QueueName]);

        var result = FactParser.Parse(fact.ToJsonString(), [Queue, OtherQueue], Zones.Kyiv);

        Assert.Equal("queue_missing", Assert.IsType<Parsed<FactData>.Failure>(result).Reason);
    }

    [Fact]
    public void Parse_QueueMissingOnlyTomorrow_FailsWithQueueMissing()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey, TomorrowKey], [QueueName]);
        fact["data"]![TomorrowKey.ToString()]!.AsObject().Remove(QueueName);

        var result = FactParser.Parse(fact.ToJsonString(), [Queue], Zones.Kyiv);

        Assert.Equal("queue_missing", Assert.IsType<Parsed<FactData>.Failure>(result).Reason);
    }

    [Fact]
    public void Parse_DayWithoutTwentyFourHours_FailsWithBadHours()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey], [QueueName]);
        fact["data"]![TodayKey.ToString()]![QueueName]!.AsObject().Remove("24");

        var result = FactParser.Parse(fact.ToJsonString(), [Queue], Zones.Kyiv);

        Assert.Equal("bad_hours", Assert.IsType<Parsed<FactData>.Failure>(result).Reason);
    }

    [Fact]
    public void Parse_UnknownHourValue_FailsWithBadHourValue()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey], [QueueName]);
        fact["data"]![TodayKey.ToString()]![QueueName]!["5"] = "maybe";

        var result = FactParser.Parse(fact.ToJsonString(), [Queue], Zones.Kyiv);

        Assert.Equal("bad_hour_value", Assert.IsType<Parsed<FactData>.Failure>(result).Reason);
    }

    [Fact]
    public void Parse_TodayDayAbsent_FailsWithTodayMissing()
    {
        var fact = DtekFiles.Fact(TodayKey, [TomorrowKey], [QueueName]);

        var result = FactParser.Parse(fact.ToJsonString(), [Queue], Zones.Kyiv);

        Assert.Equal("today_missing", Assert.IsType<Parsed<FactData>.Failure>(result).Reason);
    }

    [Fact]
    public void Parse_UpdateInUnknownFormat_FailsWithBadDateAndKeepsTheString()
    {
        const string update = "2031-03-10T12:00";
        var fact = DtekFiles.Fact(TodayKey, [TodayKey], [QueueName], update);

        var result = FactParser.Parse(fact.ToJsonString(), [Queue], Zones.Kyiv);

        var failure = Assert.IsType<Parsed<FactData>.Failure>(result);
        Assert.Equal("bad_date", failure.Reason);
        Assert.Equal(update, failure.RejectedDate);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"data":{},"today":"1930000000"}""")]
    [InlineData("""{"data":{},"today":null}""")]
    [InlineData("""{"data":{},"today":1930000000.5}""")]
    public void Parse_NotAFact_FailsWithFactUnreadable(string json)
    {
        var result = FactParser.Parse(json, [Queue], Zones.Kyiv);

        Assert.Equal("fact_unreadable", Assert.IsType<Parsed<FactData>.Failure>(result).Reason);
    }
}
