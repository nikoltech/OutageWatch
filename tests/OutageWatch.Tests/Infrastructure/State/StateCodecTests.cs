using OutageWatch.Core.Application;
using OutageWatch.Core.Domain;
using OutageWatch.Tests.TestSupport;

namespace OutageWatch.Tests.Infrastructure.State;

public class StateCodecTests
{
    private const string EmptyState = """{"Version":2,"LastSnapshot":null,"FailingSince":null,"Alerted":false,"BlockedAt":null}""";
    private static readonly DateTimeOffset Since = new(2031, 3, 10, 12, 5, 0, TimeSpan.FromHours(2));

    [Fact]
    public void Decode_StateWithoutSnapshot_ReturnsTheSameState()
    {
        var state = new CheckState(null, null, false);

        var decoded = Decode(Encode(state));

        Assert.Equal(StateCodecs.Describe(state), StateCodecs.Describe(decoded));
    }

    [Fact]
    public void Decode_SnapshotOfTwoDaysWithAddressOutage_ReturnsTheSameState()
    {
        var today = Schedules.Day(Schedules.FirstDay, (4, HourSlot.No), (5, HourSlot.First), (9, HourSlot.Second));
        var tomorrow = Schedules.DayOff(Schedules.SecondDay, 8, 9);
        var outage = new AddressOutage("Type A", "Reason A", new DateTime(2031, 3, 10, 8, 0, 0), new DateTime(2031, 3, 11, 18, 0, 0));
        var snapshot = Schedules.SnapshotOf(
        [
            Schedules.QueueOf(today, tomorrow),
            Schedules.QueueOf(today, tomorrow, Schedules.OtherQueue),
        ], outage);
        var state = new CheckState(snapshot, null, false);

        var decoded = Decode(Encode(state));

        Assert.Equal(StateCodecs.Describe(state), StateCodecs.Describe(decoded));
        Assert.Equal(2, decoded!.LastSnapshot!.Queues.Count);
    }

    [Fact]
    public void Decode_SnapshotWithoutTomorrowAndOutage_ReturnsTheSameState()
    {
        var state = new CheckState(Schedules.SnapshotOf(Schedules.DayOff(Schedules.FirstDay, 3)), null, false);

        var decoded = Decode(Encode(state));

        Assert.Equal(StateCodecs.Describe(state), StateCodecs.Describe(decoded));
        Assert.Null(decoded!.LastSnapshot!.Queues[0].Tomorrow);
        Assert.Null(decoded.LastSnapshot.AddressOutage);
    }

    [Fact]
    public void Decode_FailingStreakAnnounced_ReturnsTheSameState()
    {
        var state = new CheckState(Schedules.SnapshotOf(Schedules.DayOff(Schedules.FirstDay, 3)), Since, true);

        var decoded = Decode(Encode(state));

        Assert.Equal(Since, decoded!.FailingSince);
        Assert.True(decoded.Alerted);
        Assert.Equal(StateCodecs.Describe(state), StateCodecs.Describe(decoded));
    }

    [Fact]
    public void Decode_BlockedState_ReturnsTheSameState()
    {
        var state = new CheckState(null, Since, true, BlockedAt: Since.AddMinutes(5));

        var decoded = Decode(Encode(state));

        Assert.Equal(Since.AddMinutes(5), decoded!.BlockedAt);
        Assert.Equal(StateCodecs.Describe(state), StateCodecs.Describe(decoded));
    }

    [Fact]
    public void Encode_SameStateTwice_GivesDifferentValues()
    {
        var codec = StateCodecs.Create();
        var state = new CheckState(null, null, false);

        Assert.NotEqual(codec.Encode(state), codec.Encode(state));
    }

    [Fact]
    public void Encode_Result_RevealsNeitherQueueNorAddressOutage()
    {
        var state = new CheckState(Schedules.SnapshotOf(Schedules.DayOff(Schedules.FirstDay, 3), addressOutage: Schedules.Outage), null, false);

        var value = Convert.FromBase64String(Encode(state));

        Assert.DoesNotContain(Schedules.Queue.Value, System.Text.Encoding.UTF8.GetString(value));
        Assert.DoesNotContain(Schedules.Outage.Reason, System.Text.Encoding.UTF8.GetString(value));
    }

    [Fact]
    public void Decode_HandWrittenState_ReadsIt()
    {
        var decoded = StateCodecs.Create().Decode(StateCodecs.Seal(SnapshotState(Hours(24, "\"yes\""))));

        Assert.NotNull(decoded);
        Assert.Equal(Schedules.FirstDay, decoded.LastSnapshot!.Queues[0].Today.Date);
    }

    [Theory]
    [MemberData(nameof(NotBase64OrTooShort))]
    public void Decode_ValueNotEncrypted_ReturnsNull(string value) => Assert.Null(Decode(value));

    [Fact]
    public void Decode_ValueOfAnotherKey_ReturnsNull()
    {
        var value = StateCodecs.Create(StateCodecs.OtherKey).Encode(new CheckState(null, null, false));

        Assert.Null(Decode(value));
    }

    [Fact]
    public void Decode_TamperedValue_ReturnsNull()
    {
        var packed = Convert.FromBase64String(Encode(new CheckState(null, null, false)));
        packed[^1] ^= 1;

        Assert.Null(Decode(Convert.ToBase64String(packed)));
    }

    [Theory]
    [MemberData(nameof(UnreadablePlaintexts))]
    public void Decode_PlaintextNotAState_ReturnsNull(string plain) => Assert.Null(Decode(StateCodecs.Seal(plain)));

    public static TheoryData<string> NotBase64OrTooShort() => new()
    {
        "",
        "%%%",
        "AAAA",
        Convert.ToBase64String(new byte[27]),
    };

    public static TheoryData<string> UnreadablePlaintexts() => new()
    {
        "not json",
        "",
        "null",
        "[]",
        EmptyState.Replace("\"Version\":2", "\"Version\":3"),
        """{"Version":1,"LastSnapshot":null,"FailingSince":null,"Alerted":false}""",
        EmptyState.Replace(",\"BlockedAt\":null", ""),
        EmptyState.Replace("\"Version\":2,", ""),
        EmptyState.Replace(",\"Alerted\":false", ""),
        EmptyState.Replace("\"Alerted\":false", "\"Alerted\":null"),
        EmptyState.Replace("\"Alerted\":false", "\"Alerted\":true"),
        EmptyState.Replace("\"LastSnapshot\":null,", ""),
        SnapshotState(Hours(23, "\"yes\"")),
        SnapshotState(Hours(24, "\"bogus\"")),
        SnapshotState(Hours(24, "1")),
        SnapshotState(Hours(24, "\"yes\""), queue: "GPV-bad"),
        SnapshotState(Hours(24, "\"yes\""), queues: "[null]"),
        SnapshotState(Hours(24, "\"yes\""), queues: "[]"),
        SnapshotState(Hours(24, "\"yes\""), today: "null"),
        SnapshotState(Hours(24, "\"yes\""), tomorrowDate: "2031-03-12"),
    };

    private static string Hours(int count, string slot) => $"[{string.Join(",", Enumerable.Repeat(slot, count))}]";

    private static string SnapshotState(string hours, string queue = "GPV1.1", string? queues = null, string? today = null, string tomorrowDate = "2031-03-11")
    {
        var day = $$"""{"Date":"2031-03-10","Hours":{{hours}}}""";
        var tomorrow = $$"""{"Date":"{{tomorrowDate}}","Hours":{{hours}}}""";
        var queue1 = $$"""{"Queue":"{{queue}}","Today":{{today ?? day}},"Tomorrow":{{tomorrow}}}""";

        return $$"""{"Version":2,"LastSnapshot":{"Queues":{{queues ?? $"[{queue1}]"}},"AddressOutage":null,"UpdatedAt":"2031-03-10T12:00:00"},"FailingSince":null,"Alerted":false,"BlockedAt":null}""";
    }

    private string Encode(CheckState state) => StateCodecs.Create().Encode(state);

    private static CheckState? Decode(string value) => StateCodecs.Create().Decode(value);
}
