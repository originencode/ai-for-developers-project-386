namespace Calendar.Tests.Api;

public abstract class ApiFixture
{
    protected CalendarApiFactory Factory { get; private set; } = null!;

    protected HttpClient Client { get; private set; } = null!;

    [SetUp]
    public void BaseSetUp()
    {
        Factory = new CalendarApiFactory();
        Client = Factory.CreateClient();
    }

    [TearDown]
    public void BaseTearDown()
    {
        Client.Dispose();
        Factory.Dispose();
    }
}
