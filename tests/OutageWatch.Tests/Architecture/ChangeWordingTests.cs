using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Infrastructure.Messengers.MessageText;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Architecture;

/// <summary>
/// ChangeWordingTests guard the "what changed" list: without them a new kind of schedule change that has
/// no wording and is not marked as hidden silently disappears from the message.
/// </summary>
public class ChangeWordingTests
{
    private static readonly Moment Now = Moment.Of(new DateTimeOffset(2031, 3, 10, 14, 0, 0, TimeSpan.FromHours(2)), Zones.Kyiv);

    [Fact]
    public void Lines_EveryChangeKind_IsWordedOrSkipped()
    {
        var shown = new[] { Schedules.QueueOf(Schedules.DayOff(Schedules.FirstDay, 9)) };

        foreach (var kind in ChangeKinds())
        {
            var sample = SampleOf(kind);

            var exception = Record.Exception(() => ChangeSummary.Lines(shown, [sample], Now));

            Assert.True(exception is null, $"{kind.Name} is neither worded nor marked as hidden in ChangeSummary.Describe: {exception?.Message}");
        }
    }

    private static IEnumerable<Type> ChangeKinds() =>
        typeof(ScheduleChange).Assembly.GetExportedTypes()
            .Where(type => type.IsSubclassOf(typeof(ScheduleChange)) && !type.IsAbstract);

    private static ScheduleChange SampleOf(Type kind)
    {
        var (queue, date, interval) = (Schedules.Queue, Schedules.FirstDay, Schedules.Off(9, 10));

        return kind.Name switch
        {
            nameof(QueueAdded) => new QueueAdded(queue),
            nameof(QueueRemoved) => new QueueRemoved(queue),
            nameof(DayPublished) => new DayPublished(queue, date),
            nameof(DayWithdrawn) => new DayWithdrawn(queue, date),
            nameof(OutageAdded) => new OutageAdded(queue, date, interval),
            nameof(OutageRemoved) => new OutageRemoved(queue, date, interval),
            nameof(OutageChanged) => new OutageChanged(queue, date, interval, Schedules.Off(9, 11)),
            nameof(AddressOutageChanged) => new AddressOutageChanged(null, Schedules.Outage),
            _ => throw new InvalidOperationException(
                $"{kind.Name} has no sample: add one to SampleOf and word it in ChangeSummary.Describe (or mark it as hidden there)."),
        };
    }
}
