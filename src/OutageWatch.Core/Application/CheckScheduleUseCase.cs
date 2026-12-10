namespace OutageWatch.Core.Application;

internal sealed class CheckScheduleUseCase : ICheckSchedule
{
    public Task RunAsync(CancellationToken ct) => Task.CompletedTask;
}
