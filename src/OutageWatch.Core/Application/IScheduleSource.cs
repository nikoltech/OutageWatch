namespace OutageWatch.Core.Application;

/// <summary>IScheduleSource reads the current state from DTEK; expected failures are results, never exceptions.</summary>
public interface IScheduleSource
{
    Task<SourceResult> GetAsync(CancellationToken ct);
}
