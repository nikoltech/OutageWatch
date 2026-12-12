using OutageWatch.Notifier.Infrastructure.State;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.State;

public class StateOptionsTests
{
    private static readonly StateOptionsValidator Validator = new();

    [Fact]
    public void Validate_EnabledWithKeyOf32Bytes_Succeeds()
    {
        var result = Validator.Validate(null, new StateOptions { Enabled = true, Key = StateCodecs.Key });

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-base64!")]
    [InlineData("AAAA")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void Validate_EnabledWithKeyNot32BytesOfBase64_NamesTheSetting(string? key)
    {
        var result = Validator.Validate(null, new StateOptions { Enabled = true, Key = key });

        Assert.True(result.Failed);
        Assert.Contains("State:Key", Assert.Single(result.Failures!));
    }

    [Fact]
    public void Validate_KeyInvalid_DoesNotRepeatTheValue()
    {
        const string Leaky = "leaky-key-value";

        var result = Validator.Validate(null, new StateOptions { Enabled = true, Key = Leaky });

        Assert.DoesNotContain(Leaky, result.FailureMessage);
    }

    [Fact]
    public void Validate_Disabled_NeedsNoKey()
    {
        var result = Validator.Validate(null, new StateOptions { Enabled = false });

        Assert.True(result.Succeeded);
    }
}
