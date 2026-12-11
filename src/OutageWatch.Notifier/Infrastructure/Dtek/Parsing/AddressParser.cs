using System.Globalization;
using System.Text.Json;
using OutageWatch.Core.Domain;

namespace OutageWatch.Notifier.Infrastructure.Dtek.Parsing;

internal sealed record HouseInfo(IReadOnlyList<QueueId> Queues, AddressOutage? Outage);

internal static class AddressParser
{
    private const string DateFormat = "HH:mm dd.MM.yyyy";

    public static Parsed<HouseInfo> Parse(string body, string house)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return ParseRoot(document.RootElement, house);
        }
        catch (JsonException)
        {
            return WafPage.HasMarker(body)
                ? new Parsed<HouseInfo>.Blocked()
                : new Parsed<HouseInfo>.Failure(DtekFailure.AddressUnreadable);
        }
    }

    private static Parsed<HouseInfo> ParseRoot(JsonElement root, string house)
    {
        if (root.ValueKind != JsonValueKind.Object)
            return new Parsed<HouseInfo>.Failure(DtekFailure.AddressUnreadable);

        if (!root.TryGetProperty("result", out var result) || result.ValueKind != JsonValueKind.True)
            return new Parsed<HouseInfo>.Failure(DtekFailure.AddressRejected);

        if (!root.TryGetProperty("data", out var data)
            || data.ValueKind != JsonValueKind.Object
            || !data.TryGetProperty(house, out var houseData)
            || houseData.ValueKind != JsonValueKind.Object)
            return new Parsed<HouseInfo>.Failure(DtekFailure.HouseMissing);

        if (!TryParseQueues(houseData, out var queues, out var queuesFailure))
            return queuesFailure;

        return TryParseOutage(houseData, out var outage, out var outageFailure)
            ? new Parsed<HouseInfo>.Success(new HouseInfo(queues, outage))
            : outageFailure;
    }

    private static bool TryParseQueues(
        JsonElement house,
        out IReadOnlyList<QueueId> queues,
        out Parsed<HouseInfo>.Failure failure)
    {
        List<QueueId> found = [];
        queues = found;

        if (!house.TryGetProperty("sub_type_reason", out var reasons) || reasons.ValueKind != JsonValueKind.Array)
        {
            failure = new Parsed<HouseInfo>.Failure(DtekFailure.NoQueues);
            return false;
        }

        foreach (var reason in reasons.EnumerateArray())
        {
            if (reason.ValueKind != JsonValueKind.String)
            {
                failure = new Parsed<HouseInfo>.Failure(DtekFailure.QueueInvalid);
                return false;
            }

            try
            {
                var queue = new QueueId(reason.GetString()!);
                if (!found.Contains(queue))
                    found.Add(queue);
            }
            catch (ArgumentException)
            {
                failure = new Parsed<HouseInfo>.Failure(DtekFailure.QueueInvalid);
                return false;
            }
        }

        failure = new Parsed<HouseInfo>.Failure(DtekFailure.NoQueues);
        return found.Count > 0;
    }

    private static bool TryParseOutage(
        JsonElement house,
        out AddressOutage? outage,
        out Parsed<HouseInfo>.Failure failure)
    {
        var reason = TextOf(house, "sub_type");
        var start = TextOf(house, "start_date");
        var end = TextOf(house, "end_date");
        outage = null;
        failure = new Parsed<HouseInfo>.Failure(DtekFailure.BadDate);

        if (reason.Length == 0 && start.Length == 0 && end.Length == 0)
            return true;

        if (!TryParseDate(start, out var startDate))
        {
            failure = new Parsed<HouseInfo>.Failure(DtekFailure.BadDate, start);
            return false;
        }

        DateTime? endDate = null;
        if (end.Length > 0)
        {
            if (!TryParseDate(end, out var parsedEnd))
            {
                failure = new Parsed<HouseInfo>.Failure(DtekFailure.BadDate, end);
                return false;
            }

            endDate = parsedEnd;
        }

        outage = new AddressOutage(TextOf(house, "type"), reason, startDate, endDate);
        return true;
    }

    private static bool TryParseDate(string value, out DateTime date) =>
        DateTime.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static string TextOf(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
            return "";

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString()!.Trim(),
            JsonValueKind.Number => value.GetRawText(),
            _ => "",
        };
    }
}
