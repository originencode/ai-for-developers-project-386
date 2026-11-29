using Calendar.WebApi.Domain;

namespace Calendar.Tests;

[TestFixture]
public sealed class SlotSlicerTests
{
    private static readonly DateTime Now = new(2026, 11, 17, 9, 0, 0, DateTimeKind.Utc);

    private static AvailabilityWindow Window(DateTime startUtc, DateTime endUtc)
        => new() { StartUtc = startUtc, EndUtc = endUtc };

    [Test]
    public void SliceWindow_SlicesFromWindowStartByDuration()
    {
        var slots = SlotSlicer.SliceWindow(Now, Now.AddHours(3), 45).ToList();

        Assert.That(slots, Is.EqualTo(new[]
        {
            Now,
            Now.AddMinutes(45),
            Now.AddMinutes(90),
            Now.AddMinutes(135),
        }));
    }

    [Test]
    public void SliceWindow_TailShorterThanDuration_YieldsNoSlot()
    {
        Assert.That(SlotSlicer.SliceWindow(Now, Now.AddMinutes(30), 45), Is.Empty);
    }

    [Test]
    public void GetAlignedSlots_OverlappingWindows_DeduplicatesSlots()
    {
        var windows = new[]
        {
            Window(Now, Now.AddHours(2)), // 9:00-11:00 -> 9:00, 10:00
            Window(Now.AddHours(1), Now.AddHours(4)), // 10:00-13:00 -> 10:00, 11:00, 12:00
        };

        var slots = SlotSlicer.GetAlignedSlots(windows, 60, Now);

        Assert.That(slots, Is.EqualTo(new[] { Now, Now.AddHours(1), Now.AddHours(2), Now.AddHours(3) }));
    }

    [Test]
    public void GetAlignedSlots_ExcludesPastSlots()
    {
        var windows = new[] { Window(Now.AddHours(-2), Now.AddHours(1)) };

        var slots = SlotSlicer.GetAlignedSlots(windows, 60, Now);

        Assert.That(slots, Is.EqualTo(new[] { Now }));
    }

    [Test]
    public void GetAlignedSlots_ExcludesSlotsBeyondHorizon()
    {
        var windows = new[] { Window(Now.AddDays(20), Now.AddDays(20).AddHours(3)) };

        Assert.That(SlotSlicer.GetAlignedSlots(windows, 60, Now), Is.Empty);
    }

    [Test]
    public void GetAlignedSlots_IncludesSlotStartingExactlyAtHorizonEnd()
    {
        var horizonEnd = Now.AddDays(SlotSlicer.HorizonDays);
        var windows = new[] { Window(horizonEnd.AddHours(-1), horizonEnd.AddHours(2)) };

        var slots = SlotSlicer.GetAlignedSlots(windows, 60, Now);

        Assert.That(slots, Is.EqualTo(new[] { horizonEnd.AddHours(-1), horizonEnd }));
    }

    [Test]
    public void GetFreeSlots_ExcludesSlotsOverlappingBookingsOfAnyType()
    {
        var windows = new[] { Window(Now, Now.AddHours(3)) };
        // A 45-minute booking at 9:00 occupies 9:00-9:45.
        var bookings = new[] { new Booking { StartUtc = Now, DurationMinutes = 45 } };

        // For a 60-minute type the aligned slots are 9:00, 10:00, 11:00; only 9:00 overlaps the booking.
        var free = SlotSlicer.GetFreeSlots(windows, bookings, 60, Now);

        Assert.That(free, Is.EqualTo(new[] { Now.AddHours(1), Now.AddHours(2) }));
    }

    [Test]
    public void Overlaps_TouchingIntervals_DoNotOverlap()
    {
        Assert.That(SlotSlicer.Overlaps(Now, 30, Now.AddMinutes(30), 30), Is.False);
        Assert.That(SlotSlicer.Overlaps(Now, 30, Now.AddMinutes(29), 30), Is.True);
    }
}
