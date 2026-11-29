namespace Calendar.WebApi.Domain;

public class MeetingType
{
    public static readonly IReadOnlyCollection<int> AllowedDurationMinutes = [15, 30, 45, 60, 90, 120];

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int DurationMinutes { get; set; }
}
