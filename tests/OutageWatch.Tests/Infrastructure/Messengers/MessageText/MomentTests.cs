using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.Messengers.MessageText;

public class MomentTests
{
    private static readonly DateTimeOffset NowInKyiv = new(2031, 3, 10, 14, 0, 0, TimeSpan.FromHours(2));

    [Theory]
    [InlineData(2031, 3, 10, 8, 0, true)]
    [InlineData(2031, 3, 10, 14, 0, true)]
    [InlineData(2031, 3, 10, 14, 1, false)]
    [InlineData(2031, 3, 9, 23, 59, true)]
    [InlineData(2031, 3, 11, 0, 0, false)]
    public void IsAtOrAfter_TimeRelativeToNow_TellsWhetherItIsNotLater(int year, int month, int day, int hour, int minute, bool expected)
    {
        var moment = Moment.Of(NowInKyiv, Zones.Kyiv);

        Assert.Equal(expected, moment.IsAtOrAfter(new DateTime(year, month, day, hour, minute, 0)));
    }

    [Fact]
    public void IsAtOrAfter_NowIsLateInTheDayInUtcButNextDayInKyiv_UsesTheScheduleZone()
    {
        var moment = Moment.Of(new DateTimeOffset(2031, 3, 10, 22, 30, 0, TimeSpan.Zero), Zones.Kyiv);

        Assert.True(moment.IsAtOrAfter(new DateTime(2031, 3, 11, 0, 15, 0)));
    }
}
