using System.Text;

namespace OutageWatch.Notifier;

internal static class FailureReport
{
    public static string Describe(Exception exception)
    {
        var report = new StringBuilder();
        Append(report, exception, depth: 0);
        return report.ToString().TrimEnd();
    }

    private static void Append(StringBuilder report, Exception exception, int depth)
    {
        var indent = new string(' ', depth * 2);
        report.AppendLine($"{indent}{exception.GetType().FullName}");

        var stackTrace = exception.StackTrace ?? string.Empty;
        foreach (var line in stackTrace.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries))
            report.AppendLine($"{indent}{line}");

        var inner = exception is AggregateException aggregate
            ? aggregate.InnerExceptions
            : exception.InnerException is { } single ? [single] : [];
        foreach (var child in inner)
            Append(report, child, depth + 1);
    }
}
