using OutageWatch.Notifier.Infrastructure.Dtek;
using OutageWatch.Notifier.Infrastructure.Resilience;

namespace OutageWatch.Tests.Infrastructure.Dtek;

public class DtekOptionsTests
{
    private const string Url = "https://example.test/shutdowns";
    private const string AddressForm = "city=made-up&street=made-up";
    private const string HouseKey = "22/a";
    private const string House = $"{DtekOptions.HousePrefix}{HouseKey}";
    private static readonly TimeSpan BrowserTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(30);

    private static readonly DtekOptionsValidator Validator = new();

    [Fact]
    public void Validate_AllSettingsValid_Succeeds()
    {
        var result = Validator.Validate(null, OptionsWith(House));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_HouseWithoutPrefix_NamesTheSettingWithoutValue()
    {
        var result = Validator.Validate(null, OptionsWith(HouseKey));

        var failure = Assert.Single(result.Failures!);
        Assert.Contains("Dtek:House", failure);
        Assert.DoesNotContain(HouseKey, failure);
    }

    [Theory]
    [InlineData(DtekOptions.HousePrefix)]
    [InlineData($"{DtekOptions.HousePrefix}  ")]
    public void Validate_HouseKeyEmptyAfterPrefix_NamesTheSetting(string house)
    {
        var result = Validator.Validate(null, OptionsWith(house));

        Assert.Contains("Dtek:House", Assert.Single(result.Failures!));
    }

    [Theory]
    [InlineData("house:22:а", "22:а")]
    [InlineData("house:5", "5")]
    public void HouseKey_PrefixedHouse_ReturnsEverythingAfterThePrefix(string house, string key) =>
        Assert.Equal(key, new DtekOptions { House = house }.HouseKey);

    private static DtekOptions OptionsWith(string house) => new()
    {
        Url = Url,
        AddressForm = AddressForm,
        House = house,
        PageTimeout = BrowserTimeout,
        FactTimeout = BrowserTimeout,
        Resilience = new ResilienceOptions
        {
            Attempts = 3,
            AttemptTimeout = AttemptTimeout,
            BreakerFailures = 3,
            MaxRequestsPerRun = 10,
        },
    };
}
