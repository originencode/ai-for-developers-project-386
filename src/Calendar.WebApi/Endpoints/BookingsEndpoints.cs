using Calendar.WebApi.Data;
using Calendar.WebApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace Calendar.WebApi.Endpoints;

public static class BookingsEndpoints
{
    public static void MapBookingsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/bookings");

        group.MapGet("upcoming", UpcomingAsync).RequireOwnerToken();
        group.MapPost("", CreateAsync);
    }

    private static async Task<IResult> UpcomingAsync(
        AppDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var bookings = await db.Bookings
            .Include(booking => booking.MeetingType)
            .Where(booking => booking.StartUtc >= nowUtc)
            .OrderBy(booking => booking.StartUtc)
            .ToListAsync(cancellationToken);
        return Results.Ok(bookings.Select(booking => ToDto(booking, booking.MeetingType.Name)));
    }

    private static async Task<IResult> CreateAsync(
        BookingCreateRequest request,
        AppDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var guestName = request.GuestName?.Trim();
        if (string.IsNullOrEmpty(guestName) || guestName.Length > 100)
        {
            return Results.Problem(
                detail: "Guest name is required and must be at most 100 characters.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var meetingType = await db.MeetingTypes.FindAsync([request.MeetingTypeId], cancellationToken);
        if (meetingType is null)
        {
            return Results.Problem(
                detail: "Unknown meeting type.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var startUtc = UtcTime.Normalize(request.StartUtc);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var windows = await db.AvailabilityWindows.Where(window => window.EndUtc > nowUtc).ToListAsync(cancellationToken);
        var alignedSlots = SlotSlicer.GetAlignedSlots(windows, meetingType.DurationMinutes, nowUtc);
        if (!alignedSlots.Contains(startUtc))
        {
            return Results.Problem(
                detail: "Requested time is not a bookable slot.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var bookings = await db.Bookings
            .Where(booking => booking.StartUtc > nowUtc.AddDays(-1))
            .ToListAsync(cancellationToken);
        if (bookings.Any(booking => SlotSlicer.Overlaps(startUtc, meetingType.DurationMinutes, booking.StartUtc, booking.DurationMinutes)))
        {
            return Results.Problem(
                detail: "Slot is already booked.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var booking = new Booking
        {
            MeetingTypeId = meetingType.Id,
            GuestName = guestName,
            StartUtc = startUtc,
            DurationMinutes = meetingType.DurationMinutes,
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/bookings/{booking.Id}", ToDto(booking, meetingType.Name));
    }

    private static BookingDto ToDto(Booking booking, string meetingTypeName)
        => new(
            booking.Id,
            booking.StartUtc,
            booking.DurationMinutes,
            booking.GuestName,
            booking.MeetingTypeId,
            meetingTypeName);
}
