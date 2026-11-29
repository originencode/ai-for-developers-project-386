using Calendar.WebApi.Data;
using Calendar.WebApi.Endpoints;
using Microsoft.EntityFrameworkCore;

namespace Calendar.WebApi;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(builder.Configuration.GetConnectionString("Calendar") ?? "Data Source=calendar.db"));
        builder.Services.AddSingleton(TimeProvider.System);

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
        }

        app.MapMeetingTypesEndpoints();
        app.MapAvailabilityWindowsEndpoints();
        app.MapBookingsEndpoints();

        app.UseStaticFiles();
        if (app.Environment.WebRootPath is { } webRootPath && File.Exists(Path.Combine(webRootPath, "index.html")))
        {
            app.MapFallbackToFile("index.html");
        }

        app.Run();
    }
}
