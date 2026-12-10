using System.Text.RegularExpressions;

namespace OutageWatch.Core.Domain;

public sealed partial record QueueId
{
    /// <summary>QueueId wraps a DTEK sub-queue name in the <c>GPVn.m</c> format.</summary>
    /// <exception cref="ArgumentException">The value does not match the format.</exception>
    public QueueId(string value) =>
        Value = value is not null && Format().IsMatch(value)
            ? value
            : throw new ArgumentException("A queue id must look like GPV<n>.<m> with decimal numbers.", nameof(value));

    public string Value { get; }

    [GeneratedRegex(@"^GPV[0-9]+\.[0-9]+\z")]
    private static partial Regex Format();
}
