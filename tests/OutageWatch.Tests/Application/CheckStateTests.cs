using OutageWatch.Core.Application;

namespace OutageWatch.Tests.Application;

public class CheckStateTests
{
    private static readonly DateTimeOffset Since = new(2031, 3, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_AlertedWithoutFailingSince_Throws() =>
        Assert.Throws<ArgumentException>(() => new CheckState(null, null, Alerted: true));

    [Fact]
    public void Constructor_AlertedWithFailingSince_Keeps()
    {
        var state = new CheckState(null, Since, Alerted: true);

        Assert.True(state.Alerted);
    }

    [Fact]
    public void Constructor_NoFailure_IsNotAlerted()
    {
        var state = new CheckState(null, null, Alerted: false);

        Assert.False(state.Alerted);
    }
}
