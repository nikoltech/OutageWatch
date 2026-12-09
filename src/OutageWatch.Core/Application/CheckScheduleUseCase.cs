namespace OutageWatch.Core.Application;

internal sealed class CheckScheduleUseCase : ICheckSchedule
{
    public Task RunAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
