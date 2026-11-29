namespace Calendar.WebApi.Domain;

public class Booking
{
    public int Id { get; set; }

    public int MeetingTypeId { get; set; }

    public MeetingType MeetingType { get; set; } = null!;

    public string GuestName { get; set; } = string.Empty;

    public DateTime StartUtc { get; set; }

    // Snapshot of the meeting type's duration at booking time (see GLOSSARY.md).
    public int DurationMinutes { get; set; }

    public DateTime EndUtc => StartUtc.AddMinutes(DurationMinutes);
}
