using OutageWatch.Core.Application;

namespace OutageWatch.Tests.TestSupport;

internal sealed class FakeScheduleSource(SourceResult result) : IScheduleSource
{
    public Exception? Throws { get; set; }

    public int Calls { get; private set; }

    public Task<SourceResult> GetAsync(CancellationToken ct)
    {
        Calls++;

        return Throws is null ? Task.FromResult(result) : Task.FromException<SourceResult>(Throws);
    }
}

internal sealed class FakeStateStore(CheckState? initial = null) : IStateStore
{
    public CheckState? State { get; private set; } = initial;

    public List<CheckState> Saved { get; } = [];

    public Exception? LoadThrows { get; set; }

    public Exception? SaveThrows { get; set; }

    public Task<CheckState?> LoadAsync(CancellationToken ct) =>
        LoadThrows is null ? Task.FromResult(State) : Task.FromException<CheckState?>(LoadThrows);

    public Task SaveAsync(CheckState state, CancellationToken ct)
    {
        if (SaveThrows is not null)
            return Task.FromException(SaveThrows);

        State = state;
        Saved.Add(state);
        return Task.CompletedTask;
    }
}

internal sealed class FakeNotifier : INotifier
{
    public List<Notification> Sent { get; } = [];

    // the 1-based number of the send that fails; 0 means none
    public int FailOn { get; set; }

    public Task<bool> SendAsync(Notification notification, CancellationToken ct)
    {
        Sent.Add(notification);
        return Task.FromResult(Sent.Count != FailOn);
    }
}
