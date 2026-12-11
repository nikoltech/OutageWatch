namespace OutageWatch.Core.Application;

/// <summary>INotifier delivers a notification to one channel.</summary>
public interface INotifier
{
    /// <summary>SendAsync returns false when the channel failed in an expected way; anything else throws.</summary>
    Task<bool> SendAsync(Notification notification, CancellationToken ct);
}
