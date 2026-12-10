using OutageWatch.Notifier.Hosting;

namespace OutageWatch.Tests;

public class FailureReportTests
{
    [Fact]
    public void Describe_ListsTypesAndStackTracesWithoutMessages()
    {
        var inner = new FormatException("inner-secret");
        var thrown = Capture(() => throw new InvalidOperationException("outer-secret", inner));

        var report = FailureReport.Describe(thrown);

        Assert.Contains(nameof(InvalidOperationException), report);
        Assert.Contains(nameof(FormatException), report);
        Assert.Contains(nameof(Describe_ListsTypesAndStackTracesWithoutMessages), report);
        Assert.DoesNotContain("outer-secret", report);
        Assert.DoesNotContain("inner-secret", report);
    }

    [Fact]
    public void Describe_IncludesEveryInnerExceptionOfAggregate()
    {
        var aggregate = new AggregateException("agg-secret",
            new TimeoutException("a-secret"),
            new ArgumentException("b-secret"));

        var report = FailureReport.Describe(aggregate);

        Assert.Contains(nameof(TimeoutException), report);
        Assert.Contains(nameof(ArgumentException), report);
        Assert.DoesNotContain("secret", report);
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
