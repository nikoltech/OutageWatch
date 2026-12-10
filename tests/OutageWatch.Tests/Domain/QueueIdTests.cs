using OutageWatch.Core.Domain;

namespace OutageWatch.Tests.Domain;

public class QueueIdTests
{
    [Theory]
    [InlineData("GPV9.9")]
    [InlineData("GPV9.12")]
    [InlineData("GPV19.9")]
    public void Constructor_ValidFormat_KeepsValue(string value)
    {
        var queue = new QueueId(value);

        Assert.Equal(value, queue.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("GPV9")]
    [InlineData("GPV9.")]
    [InlineData(".9")]
    [InlineData("GPV.9")]
    [InlineData("GPV9.9.9")]
    [InlineData("gpv9.9")]
    [InlineData(" GPV9.9")]
    [InlineData("GPV9.9 ")]
    [InlineData("GPV9.9\n")]
    [InlineData("XGPV9.9")]
    [InlineData("GPV٩.٩")]
    public void Constructor_InvalidFormat_ThrowsArgumentException(string? value)
    {
        Assert.Throws<ArgumentException>(() => new QueueId(value!));
    }

    [Fact]
    public void Equals_SameValue_IsTrue()
    {
        Assert.Equal(new QueueId("GPV9.9"), new QueueId("GPV9.9"));
    }
}
