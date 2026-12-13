using OutageWatch.Core.Application;
using OutageWatch.Notifier.Infrastructure.Dtek;

namespace OutageWatch.Tests.Infrastructure.Dtek;

public class DtekFailureTests
{
    [Theory]
    [InlineData("browser_failed")]
    [InlineData("circuit_open")]
    [InlineData("rate_limited")]
    [InlineData("address_unreadable")]
    [InlineData("address_rejected")]
    public void ToResult_TemporaryCode_ReturnsUnavailable(string code) =>
        Assert.Equal(new SourceResult.Unavailable(code), DtekFailure.ToResult(code));

    [Theory]
    [InlineData("house_missing")]
    [InlineData("no_queues")]
    [InlineData("queue_invalid")]
    [InlineData("queue_missing")]
    [InlineData("bad_hours")]
    [InlineData("bad_hour_value")]
    [InlineData("today_missing")]
    [InlineData("fact_unreadable")]
    [InlineData("bad_date")]
    public void ToResult_PermanentCode_ReturnsFailed(string code) =>
        Assert.Equal(new SourceResult.Failed(code), DtekFailure.ToResult(code));

    [Fact]
    public void ToResult_UndeclaredCode_ReturnsFailed() =>
        Assert.Equal(new SourceResult.Failed("made_up"), DtekFailure.ToResult("made_up"));
}
