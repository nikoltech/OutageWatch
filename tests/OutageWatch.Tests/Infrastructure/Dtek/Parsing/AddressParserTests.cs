using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Infrastructure.Dtek;
using OutageWatch.Notifier.Infrastructure.Dtek.Parsing;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Dtek.Parsing;

public class AddressParserTests
{
    private const string WafPageBody = "<html><script src=\"/_Incapsula_Resource\"></script></html>";

    [Fact]
    public void Parse_HouseWithTwoQueuesAndNoOutage_ReturnsQueuesInOrderWithoutOutage()
    {
        var result = AddressParser.Parse(DtekFiles.ReadAddress(), "22/а");

        var house = Assert.IsType<Parsed<HouseInfo>.Success>(result).Value;
        Assert.Equal([new QueueId("GPV9.1"), new QueueId("GPV9.2")], house.Queues);
        Assert.Null(house.Outage);
    }

    [Fact]
    public void Parse_HouseKeyWithCommaAndLetters_FindsHouseByExactKey()
    {
        var result = AddressParser.Parse(DtekFiles.ReadAddress(), "22А,24");

        var house = Assert.IsType<Parsed<HouseInfo>.Success>(result).Value;
        Assert.Equal([new QueueId("GPV9.3")], house.Queues);
    }

    [Fact]
    public void Parse_OutageWithoutEnd_ReturnsOutageWithNullEnd()
    {
        var result = AddressParser.Parse(DtekFiles.ReadAddress(), "22А,24");

        var outage = Assert.IsType<Parsed<HouseInfo>.Success>(result).Value.Outage;
        Assert.Equal(new AddressOutage("2", "Reason A", new DateTime(2031, 3, 10, 8, 0, 0), null), outage);
    }

    [Fact]
    public void Parse_OutageEndingNextDay_ReturnsBothDates()
    {
        var result = AddressParser.Parse(DtekFiles.ReadAddress(), "7");

        var outage = Assert.IsType<Parsed<HouseInfo>.Success>(result).Value.Outage;
        Assert.Equal(
            new AddressOutage("1", "Planned repair", new DateTime(2031, 3, 10, 22, 30, 0), new DateTime(2031, 3, 11, 2, 15, 0)),
            outage);
    }

    [Fact]
    public void Parse_HouseWithoutQueues_FailsWithNoQueues()
    {
        var result = AddressParser.Parse(DtekFiles.ReadAddress(), "б/н");

        Assert.Equal("no_queues", Assert.IsType<Parsed<HouseInfo>.Failure>(result).Reason);
    }

    [Fact]
    public void Parse_HouseNotInResponse_FailsWithHouseMissing()
    {
        var result = AddressParser.Parse(DtekFiles.ReadAddress(), "22");

        Assert.Equal("house_missing", Assert.IsType<Parsed<HouseInfo>.Failure>(result).Reason);
    }

    [Fact]
    public void Parse_ResultIsFalse_FailsWithAddressRejected()
    {
        var result = AddressParser.Parse("""{"result": false, "data": {}}""", "22");

        Assert.Equal("address_rejected", Assert.IsType<Parsed<HouseInfo>.Failure>(result).Reason);
    }

    [Fact]
    public void Parse_OutageWithoutStartDate_FailsWithBadDate()
    {
        var result = AddressParser.Parse(DtekFiles.ReadAddress(), "9");

        var failure = Assert.IsType<Parsed<HouseInfo>.Failure>(result);
        Assert.Equal("bad_date", failure.Reason);
        Assert.Equal("", failure.RejectedDate);
    }

    [Fact]
    public void Parse_DateInUnknownFormat_FailsWithBadDateAndKeepsTheString()
    {
        var result = AddressParser.Parse(DtekFiles.ReadAddress(), "11");

        var failure = Assert.IsType<Parsed<HouseInfo>.Failure>(result);
        Assert.Equal("bad_date", failure.Reason);
        Assert.Equal("2031-03-10 08:00", failure.RejectedDate);
    }

    [Fact]
    public void Parse_QueueNameInUnknownFormat_FailsWithQueueInvalid()
    {
        var result = AddressParser.Parse(DtekFiles.ReadAddress(), "13");

        Assert.Equal("queue_invalid", Assert.IsType<Parsed<HouseInfo>.Failure>(result).Reason);
    }

    [Fact]
    public void Parse_RepeatedQueue_KeepsItOnce()
    {
        var body = """{"result": true, "data": {"1": {"sub_type_reason": ["GPV9.1", "GPV9.1"]}}}""";

        var result = AddressParser.Parse(body, "1");

        Assert.Single(Assert.IsType<Parsed<HouseInfo>.Success>(result).Value.Queues);
    }

    [Fact]
    public void Parse_NotJsonWithWafMarker_ReturnsBlocked()
    {
        var result = AddressParser.Parse(WafPageBody, "22");

        Assert.IsType<Parsed<HouseInfo>.Blocked>(result);
    }

    [Fact]
    public void Parse_NotJsonWithoutWafMarker_FailsWithAddressUnreadable()
    {
        var result = AddressParser.Parse("<html>maintenance</html>", "22");

        Assert.Equal("address_unreadable", Assert.IsType<Parsed<HouseInfo>.Failure>(result).Reason);
    }
}
