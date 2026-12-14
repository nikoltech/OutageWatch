using System.Net;

namespace OutageWatch.Notifier.Infrastructure.Dtek;

internal static class AddressRequest
{
    /// <summary>Body is the urlencoded <c>getHomeNum</c> request for the city and street, taken verbatim; no <c>updateFact</c>, no house.</summary>
    public static string Body(string city, string street) =>
        string.Join('&',
            Pair("method", "getHomeNum"),
            Pair("data[0][name]", "city"),
            Pair("data[0][value]", city),
            Pair("data[1][name]", "street"),
            Pair("data[1][value]", street));

    private static string Pair(string key, string value) => $"{WebUtility.UrlEncode(key)}={WebUtility.UrlEncode(value)}";
}
