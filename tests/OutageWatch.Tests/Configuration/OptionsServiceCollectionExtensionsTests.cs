using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OutageWatch.Notifier.Configuration;

namespace OutageWatch.Tests.Configuration;

public class OptionsServiceCollectionExtensionsTests
{
    private const string SectionName = "Sample";

    [Fact]
    public void AddValidatedOptions_CalledTwice_RegistersBindingAndValidatorOnce()
    {
        var services = RegisterTwice([]);

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IConfigureOptions<SampleOptions>));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IValidateOptions<SampleOptions>));
    }

    [Fact]
    public void AddValidatedOptions_CalledTwice_BindsCollectionOnce()
    {
        var services = RegisterTwice(new Dictionary<string, string?>
        {
            [$"{SectionName}:Items:0"] = "a",
            [$"{SectionName}:Items:1"] = "b",
        });
        using var provider = services.BuildServiceProvider();

        var items = provider.GetRequiredService<IOptions<SampleOptions>>().Value.Items;

        Assert.Equal(["a", "b"], items);
    }

    [Fact]
    public void AddValidatedOptions_CalledTwiceWithEmptyItems_ThrowsOnValue()
    {
        var services = RegisterTwice([]);
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<SampleOptions>>();

        Assert.Throws<OptionsValidationException>(() => options.Value);
    }

    private static ServiceCollection RegisterTwice(Dictionary<string, string?> values)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();

        services.AddValidatedOptions<SampleOptions, SampleOptionsValidator>(config, SectionName);
        services.AddValidatedOptions<SampleOptions, SampleOptionsValidator>(config, SectionName);

        return services;
    }

    private sealed class SampleOptions
    {
        public List<string> Items { get; set; } = [];
    }

    private sealed class SampleOptionsValidator : IValidateOptions<SampleOptions>
    {
        public ValidateOptionsResult Validate(string? name, SampleOptions options) =>
            options.Items.Count == 0 ? ValidateOptionsResult.Fail("Sample:Items must not be empty") : ValidateOptionsResult.Success;
    }
}
