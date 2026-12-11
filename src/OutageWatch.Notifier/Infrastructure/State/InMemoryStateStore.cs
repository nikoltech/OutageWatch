using OutageWatch.Core.Application;

namespace OutageWatch.Notifier.Infrastructure.State;

// a placeholder until the real store of stage 6: nothing survives the process
internal sealed class InMemoryStateStore : IStateStore
{
    private CheckState? state;

    public Task<CheckState?> LoadAsync(CancellationToken ct) => Task.FromResult(state);

    public Task SaveAsync(CheckState value, CancellationToken ct)
    {
        state = value;
        return Task.CompletedTask;
    }
}
