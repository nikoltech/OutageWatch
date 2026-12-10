using System.Text;

namespace OutageWatch.Notifier.Hosting;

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

        foreach (var child in InnerExceptionsOf(exception))
            Append(report, child, depth + 1);
    }

    private static IEnumerable<Exception> InnerExceptionsOf(Exception exception) => exception switch
    {
        AggregateException aggregate => aggregate.InnerExceptions,
        { InnerException: { } inner } => [inner],
        _ => [],
    };
}
