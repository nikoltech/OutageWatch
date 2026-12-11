namespace OutageWatch.Notifier.Infrastructure.Dtek.Parsing;

/// <summary>Parsed is the outcome of reading one DTEK response; a Failure reason is a code that holds no personal data.</summary>
internal abstract record Parsed<T>
{
    private Parsed()
    {
    }

    public sealed record Success(T Value) : Parsed<T>;

    /// <summary>Failure may carry the rejected date string: it is the one value safe to log, to learn a new format.</summary>
    public sealed record Failure(string Reason, string? RejectedDate = null) : Parsed<T>;

    public sealed record Blocked : Parsed<T>;

    public sealed record ScheduleMissing : Parsed<T>;
}
