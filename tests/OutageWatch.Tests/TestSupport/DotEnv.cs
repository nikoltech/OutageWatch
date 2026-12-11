namespace OutageWatch.Tests.TestSupport;

internal static class DotEnv
{
    /// <summary>Read returns the named settings from the environment, falling back to the nearest .env file upwards.</summary>
    /// <exception cref="InvalidOperationException">A setting is found in neither.</exception>
    public static Dictionary<string, string> Read(params string[] keys)
    {
        var fromFile = ReadFile();
        Dictionary<string, string> settings = [];

        foreach (var key in keys)
        {
            var value = Environment.GetEnvironmentVariable(key);
            if (string.IsNullOrEmpty(value))
                fromFile.TryGetValue(key, out value);

            settings[key] = value ?? throw new InvalidOperationException($"{key} is set neither in the environment nor in .env.");
        }

        return settings;
    }

    private static Dictionary<string, string> ReadFile()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var path = Path.Combine(folder.FullName, ".env");
            if (File.Exists(path))
                return Parse(File.ReadAllLines(path));
        }

        return [];
    }

    private static Dictionary<string, string> Parse(IEnumerable<string> lines) => lines
        .Select(line => line.Trim())
        .Where(line => line.Length > 0 && !line.StartsWith('#') && line.Contains('='))
        .Select(line => line.Split('=', 2))
        .ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim().Trim('"'));
}
