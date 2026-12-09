namespace OutageWatch.Notifier;

public sealed class RunOptions
{
    public const string SectionName = "Run";

    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);
}
