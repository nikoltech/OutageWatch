using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Infrastructure.Dtek;
using OutageWatch.Notifier.Infrastructure.Dtek.Parsing;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Dtek.Parsing;

public class SnapshotParserTests
{
    private const string House = "22/а";
    private const long TodayKey = 1930000000;
    private const string WafPage = "<html><script src=\"/_Incapsula_Resource\"></script></html>";
    private const string PageWithoutFact = "<html><script>var DisconSchedule = {};</script><script src=\"/_Incapsula_Resource\"></script></html>";

    private static readonly string[] HouseQueues = ["GPV9.1", "GPV9.2"];

    [Fact]
    public void Parse_FactAndAddress_BuildsSnapshotOfTheHouseQueues()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey], ["GPV9.1", "GPV9.2", "GPV9.3"]);
        var raw = new RawPage("", fact.ToJsonString(), DtekFiles.ReadAddress());

        var result = SnapshotParser.Parse(raw, House, Zones.Kyiv);

        var snapshot = Assert.IsType<Parsed<Snapshot>.Success>(result).Value;
        Assert.Equal(HouseQueues, snapshot.Queues.Select(queue => queue.Queue.Value));
        Assert.Null(snapshot.AddressOutage);
        Assert.Equal(new DateTime(2031, 3, 10, 12, 0, 0), snapshot.UpdatedAt);
    }

    [Fact]
    public void Parse_HouseWithOutage_SnapshotCarriesIt()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey], ["GPV9.3"]);
        var raw = new RawPage("", fact.ToJsonString(), DtekFiles.ReadAddress());

        var result = SnapshotParser.Parse(raw, "22А,24", Zones.Kyiv);

        Assert.NotNull(Assert.IsType<Parsed<Snapshot>.Success>(result).Value.AddressOutage);
    }

    [Fact]
    public void Parse_PageWithoutFactButWithWafMarker_ReturnsBlocked()
    {
        var result = SnapshotParser.Parse(new RawPage(WafPage, null, ""), House, Zones.Kyiv);

        Assert.IsType<Parsed<Snapshot>.Blocked>(result);
    }

    [Fact]
    public void Parse_PageWithScheduleMarkupButNoFact_ReturnsScheduleMissing()
    {
        var result = SnapshotParser.Parse(new RawPage(PageWithoutFact, null, ""), House, Zones.Kyiv);

        Assert.IsType<Parsed<Snapshot>.ScheduleMissing>(result);
    }

    [Fact]
    public void Parse_PageWithoutFactAndWithoutWafMarker_ReturnsScheduleMissing()
    {
        var result = SnapshotParser.Parse(new RawPage("<html></html>", null, ""), House, Zones.Kyiv);

        Assert.IsType<Parsed<Snapshot>.ScheduleMissing>(result);
    }

    [Fact]
    public void Parse_AddressResponseBlocked_ReturnsBlocked()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey], HouseQueues);

        var result = SnapshotParser.Parse(new RawPage("", fact.ToJsonString(), WafPage), House, Zones.Kyiv);

        Assert.IsType<Parsed<Snapshot>.Blocked>(result);
    }

    [Fact]
    public void Parse_HouseNotInAddressResponse_FailsWithHouseMissing()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey], HouseQueues);
        var raw = new RawPage("", fact.ToJsonString(), DtekFiles.ReadAddress());

        var result = SnapshotParser.Parse(raw, "22", Zones.Kyiv);

        Assert.Equal("house_missing", Assert.IsType<Parsed<Snapshot>.Failure>(result).Reason);
    }

    [Fact]
    public void Parse_QueueOfHouseNotInFact_FailsWithQueueMissing()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey], ["GPV9.1"]);
        var raw = new RawPage("", fact.ToJsonString(), DtekFiles.ReadAddress());

        var result = SnapshotParser.Parse(raw, House, Zones.Kyiv);

        Assert.Equal("queue_missing", Assert.IsType<Parsed<Snapshot>.Failure>(result).Reason);
    }

    [Fact]
    public void Parse_BadOutageDate_FailureKeepsRejectedDate()
    {
        var fact = DtekFiles.Fact(TodayKey, [TodayKey], ["GPV9.1"]);
        var raw = new RawPage("", fact.ToJsonString(), DtekFiles.ReadAddress());

        var result = SnapshotParser.Parse(raw, "11", Zones.Kyiv);

        Assert.Equal("2031-03-10 08:00", Assert.IsType<Parsed<Snapshot>.Failure>(result).RejectedDate);
    }

    [Fact]
    public void ToString_RawPageWithContent_DoesNotRevealContent()
    {
        const string secret = "private-body";

        var text = new RawPage(secret, secret, secret).ToString();

        Assert.DoesNotContain(secret, text);
    }
}
