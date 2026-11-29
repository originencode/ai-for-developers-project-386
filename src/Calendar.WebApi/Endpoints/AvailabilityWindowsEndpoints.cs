using Calendar.WebApi.Data;
using Calendar.WebApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace Calendar.WebApi.Endpoints;

public static class AvailabilityWindowsEndpoints
{
    public static void MapAvailabilityWindowsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/availability-windows");

        group.MapGet("", ListAsync).RequireOwnerToken();
        group.MapPost("", CreateAsync).RequireOwnerToken();
        group.MapDelete("{id:int}", DeleteAsync).RequireOwnerToken();
    }

    private static async Task<IResult> ListAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var windows = await db.AvailabilityWindows.OrderBy(window => window.StartUtc).ToListAsync(cancellationToken);
        return Results.Ok(windows.Select(window => new AvailabilityWindowDto(window.Id, window.StartUtc, window.EndUtc)));
    }

    private static async Task<IResult> CreateAsync(
        AvailabilityWindowCreateRequest request,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var startUtc = UtcTime.Normalize(request.StartUtc);
        var endUtc = UtcTime.Normalize(request.EndUtc);
        if (startUtc >= endUtc)
        {
            return Results.Problem(
                detail: "Window start must be before its end.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var window = new AvailabilityWindow { StartUtc = startUtc, EndUtc = endUtc };
        db.AvailabilityWindows.Add(window);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created(
            $"/api/availability-windows/{window.Id}",
            new AvailabilityWindowDto(window.Id, window.StartUtc, window.EndUtc));
    }

    private static async Task<IResult> DeleteAsync(int id, AppDbContext db, CancellationToken cancellationToken)
    {
        var window = await db.AvailabilityWindows.FindAsync([id], cancellationToken);
        if (window is null)
        {
            return Results.Problem(detail: "Availability window not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var bookings = await db.Bookings
            .Select(booking => new { booking.StartUtc, booking.DurationMinutes })
            .ToListAsync(cancellationToken);
        var hasBookingsInside = bookings.Any(booking =>
            booking.StartUtc < window.EndUtc && window.StartUtc < booking.StartUtc.AddMinutes(booking.DurationMinutes));
        if (hasBookingsInside)
        {
            return Results.Problem(
                detail: "Availability window contains bookings and cannot be deleted.",
                statusCode: StatusCodes.Status409Conflict);
        }

        db.AvailabilityWindows.Remove(window);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }
}
