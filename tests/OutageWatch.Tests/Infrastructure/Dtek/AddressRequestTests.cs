using OutageWatch.Notifier.Infrastructure.Dtek;

namespace OutageWatch.Tests.Infrastructure.Dtek;

public class AddressRequestTests
{
    private const string City = "с. Вигадане";
    private const string Street = "вул. Тестова";

    private const string ExpectedBody =
        "method=getHomeNum"
        + "&data%5B0%5D%5Bname%5D=city"
        + "&data%5B0%5D%5Bvalue%5D=%D1%81.+%D0%92%D0%B8%D0%B3%D0%B0%D0%B4%D0%B0%D0%BD%D0%B5"
        + "&data%5B1%5D%5Bname%5D=street"
        + "&data%5B1%5D%5Bvalue%5D=%D0%B2%D1%83%D0%BB.+%D0%A2%D0%B5%D1%81%D1%82%D0%BE%D0%B2%D0%B0";

    [Fact]
    public void Body_CityAndStreet_BuildsGetHomeNumForm()
    {
        var body = AddressRequest.Body(City, Street);

        Assert.Equal(ExpectedBody, body);
    }
}
