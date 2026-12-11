namespace OutageWatch.Core.Application;

/// <summary>IStateStore keeps the <see cref="CheckState"/> between runs; its failures are exceptions.</summary>
public interface IStateStore
{
    /// <summary>LoadAsync returns the saved state, or null when none has been saved yet.</summary>
    Task<CheckState?> LoadAsync(CancellationToken ct);

    Task SaveAsync(CheckState state, CancellationToken ct);
}
