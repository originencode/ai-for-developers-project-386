using Calendar.WebApi.Data;
using Calendar.WebApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace Calendar.WebApi.Endpoints;

public static class MeetingTypesEndpoints
{
    public static void MapMeetingTypesEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/meeting-types");

        group.MapGet("", ListAsync);
        group.MapGet("{id:int}/slots", GetSlotsAsync);
        group.MapPost("", CreateAsync).RequireOwnerToken();
        group.MapPut("{id:int}", UpdateAsync).RequireOwnerToken();
        group.MapDelete("{id:int}", DeleteAsync).RequireOwnerToken();
    }

    private static async Task<IResult> ListAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var meetingTypes = await db.MeetingTypes.OrderBy(meetingType => meetingType.Name).ToListAsync(cancellationToken);
        return Results.Ok(meetingTypes.Select(ToDto));
    }

    private static async Task<IResult> GetSlotsAsync(
        int id,
        AppDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var meetingType = await db.MeetingTypes.FindAsync([id], cancellationToken);
        if (meetingType is null)
        {
            return Results.Problem(detail: "Meeting type not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        // Bookings can't outlast the longest duration, so anything older than a day is irrelevant.
        var windows = await db.AvailabilityWindows.Where(window => window.EndUtc > nowUtc).ToListAsync(cancellationToken);
        var bookings = await db.Bookings.Where(booking => booking.StartUtc > nowUtc.AddDays(-1)).ToListAsync(cancellationToken);
        var slots = SlotSlicer.GetFreeSlots(windows, bookings, meetingType.DurationMinutes, nowUtc);
        return Results.Ok(slots);
    }

    private static async Task<IResult> CreateAsync(
        MeetingTypeUpsertRequest request,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var error = Validate(request);
        if (error is not null)
        {
            return error;
        }

        var meetingType = new MeetingType
        {
            Name = request.Name!.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            DurationMinutes = request.DurationMinutes,
        };
        db.MeetingTypes.Add(meetingType);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/meeting-types/{meetingType.Id}", ToDto(meetingType));
    }

    private static async Task<IResult> UpdateAsync(
        int id,
        MeetingTypeUpsertRequest request,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var meetingType = await db.MeetingTypes.FindAsync([id], cancellationToken);
        if (meetingType is null)
        {
            return Results.Problem(detail: "Meeting type not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var error = Validate(request);
        if (error is not null)
        {
            return error;
        }

        meetingType.Name = request.Name!.Trim();
        meetingType.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        meetingType.DurationMinutes = request.DurationMinutes;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToDto(meetingType));
    }

    private static async Task<IResult> DeleteAsync(int id, AppDbContext db, CancellationToken cancellationToken)
    {
        var meetingType = await db.MeetingTypes.FindAsync([id], cancellationToken);
        if (meetingType is null)
        {
            return Results.Problem(detail: "Meeting type not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var hasBookings = await db.Bookings.AnyAsync(booking => booking.MeetingTypeId == id, cancellationToken);
        if (hasBookings)
        {
            return Results.Problem(
                detail: "Meeting type has bookings and cannot be deleted.",
                statusCode: StatusCodes.Status409Conflict);
        }

        db.MeetingTypes.Remove(meetingType);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static IResult? Validate(MeetingTypeUpsertRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100)
        {
            return Results.Problem(
                detail: "Name is required and must be at most 100 characters.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        if (request.Description?.Length > 500)
        {
            return Results.Problem(
                detail: "Description must be at most 500 characters.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        if (!MeetingType.AllowedDurationMinutes.Contains(request.DurationMinutes))
        {
            return Results.Problem(
                detail: $"Duration must be one of: {string.Join(", ", MeetingType.AllowedDurationMinutes)} minutes.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        return null;
    }

    private static MeetingTypeDto ToDto(MeetingType meetingType)
        => new(meetingType.Id, meetingType.Name, meetingType.Description, meetingType.DurationMinutes);
}
