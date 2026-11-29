namespace Calendar.WebApi.Domain;

public static class SlotSlicer
{
    public const int HorizonDays = 14;

    public static bool Overlaps(DateTime startUtcA, int durationMinutesA, DateTime startUtcB, int durationMinutesB)
        => startUtcA < startUtcB.AddMinutes(durationMinutesB) && startUtcB < startUtcA.AddMinutes(durationMinutesA);

    // Slots are sliced independently from each window's start with a step equal to the
    // meeting type's duration; a slot must fit entirely inside its window.
    public static IEnumerable<DateTime> SliceWindow(DateTime windowStartUtc, DateTime windowEndUtc, int durationMinutes)
    {
        for (var start = windowStartUtc; start.AddMinutes(durationMinutes) <= windowEndUtc; start = start.AddMinutes(durationMinutes))
        {
            yield return start;
        }
    }

    // Aligned slot starts across all windows within [now, now + horizon], deduplicated and sorted.
    public static IReadOnlyList<DateTime> GetAlignedSlots(
        IEnumerable<AvailabilityWindow> windows,
        int durationMinutes,
        DateTime nowUtc)
    {
        var horizonEndUtc = nowUtc.AddDays(HorizonDays);
        return windows
            .SelectMany(window => SliceWindow(window.StartUtc, window.EndUtc, durationMinutes))
            .Where(start => start >= nowUtc && start <= horizonEndUtc)
            .Distinct()
            .Order()
            .ToList();
    }

    // A slot is free unless it overlaps any existing booking, whatever the booking's meeting type.
    public static IReadOnlyList<DateTime> GetFreeSlots(
        IEnumerable<AvailabilityWindow> windows,
        IEnumerable<Booking> bookings,
        int durationMinutes,
        DateTime nowUtc)
    {
        var taken = bookings.Select(booking => (booking.StartUtc, booking.DurationMinutes)).ToList();
        return GetAlignedSlots(windows, durationMinutes, nowUtc)
            .Where(start => !taken.Any(booking => Overlaps(start, durationMinutes, booking.StartUtc, booking.DurationMinutes)))
            .ToList();
    }
}
