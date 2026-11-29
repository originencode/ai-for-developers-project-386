namespace Calendar.WebApi.Endpoints;

public sealed record MeetingTypeDto(int Id, string Name, string? Description, int DurationMinutes);

public sealed record MeetingTypeUpsertRequest(string? Name, string? Description, int DurationMinutes);

public sealed record AvailabilityWindowDto(int Id, DateTime StartUtc, DateTime EndUtc);

public sealed record AvailabilityWindowCreateRequest(DateTime StartUtc, DateTime EndUtc);

public sealed record BookingCreateRequest(int MeetingTypeId, DateTime StartUtc, string? GuestName);

public sealed record BookingDto(
    int Id,
    DateTime StartUtc,
    int DurationMinutes,
    string GuestName,
    int MeetingTypeId,
    string MeetingTypeName);
