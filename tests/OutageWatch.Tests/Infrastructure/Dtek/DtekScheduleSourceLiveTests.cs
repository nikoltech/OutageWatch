using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Hosting;

namespace OutageWatch.Tests.Infrastructure.Dtek;

public class DtekScheduleSourceLiveTests
{
    private const string AddressFormKey = "Dtek__AddressForm";
    private const string HouseKey = "Dtek__House";
    private const string NoRetries = "--Resilience:Attempts=1";

    // asserts only the kind of result and prints nothing: the settings are private
    [Fact(Explicit = true)]
    [Trait("Browser", "live")]
    public async Task GetAsync_RealSite_ReturnsOk()
    {
        var settings = ReadSettings();
        using var host = NotifierHost.Build(
            [$"--Dtek:AddressForm={settings[AddressFormKey]}", $"--Dtek:House={settings[HouseKey]}", NoRetries]);
        await using var scope = host.Services.CreateAsyncScope();
        var source = scope.ServiceProvider.GetRequiredService<IScheduleSource>();

        var result = await source.GetAsync(TestContext.Current.CancellationToken);

        var ok = result as SourceResult.Ok;
        Assert.True(ok is not null, Describe(result));
        Assert.True(ok.Snapshot.Queues.Count >= 1, "The snapshot has no queues.");
    }

    // a failure reason is a code without personal data; any other result is named by its type only
    private static string Describe(SourceResult result) => result switch
    {
        SourceResult.Failed failed => $"Failed: {failed.Reason}",
        SourceResult.Unavailable unavailable => $"Unavailable: {unavailable.Reason}",
        _ => result.GetType().Name,
    };

    private static Dictionary<string, string> ReadSettings()
    {
        var fromFile = ReadDotEnv();
        Dictionary<string, string> settings = [];

        foreach (var key in new[] { AddressFormKey, HouseKey })
        {
            var value = Environment.GetEnvironmentVariable(key);
            if (string.IsNullOrEmpty(value))
                fromFile.TryGetValue(key, out value);

            settings[key] = value ?? throw new InvalidOperationException($"{key} is set neither in the environment nor in .env.");
        }

        return settings;
    }

    private static Dictionary<string, string> ReadDotEnv()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var path = Path.Combine(folder.FullName, ".env");
            if (File.Exists(path))
                return ParseDotEnv(File.ReadAllLines(path));
        }

        return [];
    }

    private static Dictionary<string, string> ParseDotEnv(IEnumerable<string> lines) => lines
        .Select(line => line.Trim())
        .Where(line => line.Length > 0 && !line.StartsWith('#') && line.Contains('='))
        .Select(line => line.Split('=', 2))
        .ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim().Trim('"'));
}
