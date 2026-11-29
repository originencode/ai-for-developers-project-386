using Calendar.WebApi;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Calendar.Tests.Api;

public sealed class CalendarApiFactory : WebApplicationFactory<Program>
{
    public const string OwnerToken = "test-owner-token";

    private readonly string databasePath = Path.Combine(Path.GetTempPath(), $"calendar-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Calendar"] = $"Data Source={databasePath};Pooling=False",
                [OwnerTokenKey] = OwnerToken,
            }));

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (File.Exists(databasePath))
        {
            File.Delete(databasePath);
        }
    }

    private const string OwnerTokenKey = "Owner:Token";
}
