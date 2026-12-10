using System.Text.Json.Nodes;

namespace OutageWatch.Tests.TestSupport;

internal static class DtekFiles
{
    public const long RealFactToday = 1796767200;

    public static string ReadFact() => Read("schedule.json");

    public static string ReadAddress() => Read("address.json");

    public static string ReadPage() => Read("shutdowns.html");

    /// <summary>Fact builds a fact JSON whose days hold every given queue with all hours on.</summary>
    public static JsonObject Fact(long today, long[] dayKeys, string[] queues, string update = "10.03.2031 12:00")
    {
        var data = new JsonObject();

        foreach (var dayKey in dayKeys)
        {
            var day = new JsonObject();

            foreach (var queue in queues)
                day[queue] = Hours("yes");

            data[dayKey.ToString()] = day;
        }

        return new JsonObject { ["data"] = data, ["update"] = update, ["today"] = today };
    }

    public static JsonObject Hours(string value)
    {
        var hours = new JsonObject();

        for (var hour = 1; hour <= 24; hour++)
            hours[hour.ToString()] = value;

        return hours;
    }

    private static string Read(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Infrastructure", "Dtek", name));
}
