using OutageWatch.Notifier.Hosting;

namespace OutageWatch.Tests.Hosting;

public class FailureReportTests
{
    private const string Secret = "secret";
    private const string OuterMessage = $"outer-{Secret}";
    private const string InnerMessage = $"inner-{Secret}";
    private const string AggregateMessage = $"agg-{Secret}";

    [Fact]
    public void Describe_ExceptionWithInner_ListsTypesAndStackTracesWithoutMessages()
    {
        var inner = new FormatException(InnerMessage);
        var thrown = Capture(() => throw new InvalidOperationException(OuterMessage, inner));

        var report = FailureReport.Describe(thrown);

        Assert.Contains(nameof(InvalidOperationException), report);
        Assert.Contains(nameof(FormatException), report);
        Assert.Contains(nameof(Describe_ExceptionWithInner_ListsTypesAndStackTracesWithoutMessages), report);
        Assert.DoesNotContain(OuterMessage, report);
        Assert.DoesNotContain(InnerMessage, report);
    }

    [Fact]
    public void Describe_AggregateException_IncludesEveryInnerException()
    {
        var aggregate = new AggregateException(AggregateMessage,
            new TimeoutException($"a-{Secret}"),
            new ArgumentException($"b-{Secret}"));

        var report = FailureReport.Describe(aggregate);

        Assert.Contains(nameof(TimeoutException), report);
        Assert.Contains(nameof(ArgumentException), report);
        Assert.DoesNotContain(Secret, report);
    }

    private static Exception Capture(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            return ex;
        }

        throw new InvalidOperationException("The action did not throw");
    }
}
