namespace Calendar.WebApi.Domain;

public class AvailabilityWindow
{
    public int Id { get; set; }

    public DateTime StartUtc { get; set; }

    public DateTime EndUtc { get; set; }
}
