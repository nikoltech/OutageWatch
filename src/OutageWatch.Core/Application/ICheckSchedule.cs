namespace OutageWatch.Core.Application;

/// <summary>ICheckSchedule runs one check-compare-notify pass and returns.</summary>
public interface ICheckSchedule
{
    Task RunAsync(CancellationToken cancellationToken);
}
