using System.Net;
using System.Net.Http.Json;
using Calendar.WebApi.Endpoints;

namespace Calendar.Tests.Api;

[TestFixture]
public sealed class BookingsApiTests : ApiFixture
{
    [Test]
    public async Task Create_ValidSlot_Returns201WithSnapshot()
    {
        var typeId = await TestApi.CreateMeetingTypeAsync(Client, durationMinutes: 45, name: "Deep dive");
        await TestApi.CreateWindowAsync(Client, TestApi.TomorrowAt(9), TestApi.TomorrowAt(12));

        using var response = await Client.PostAsJsonAsync(
            "/api/bookings",
            new BookingCreateRequest(typeId, TestApi.TomorrowAt(9), "Alice"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var booking = await response.Content.ReadFromJsonAsync<BookingDto>();
        Assert.That(booking, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(booking!.GuestName, Is.EqualTo("Alice"));
            Assert.That(booking.MeetingTypeName, Is.EqualTo("Deep dive"));
            Assert.That(booking.DurationMinutes, Is.EqualTo(45));
            Assert.That(booking.StartUtc, Is.EqualTo(TestApi.TomorrowAt(9)));
            Assert.That(booking.StartUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
        });
    }

    [Test]
    public async Task Create_SameSlotTwice_Returns409()
    {
        var typeId = await TestApi.CreateMeetingTypeAsync(Client);
        await TestApi.CreateWindowAsync(Client, TestApi.TomorrowAt(9), TestApi.TomorrowAt(12));
        var body = new BookingCreateRequest(typeId, TestApi.TomorrowAt(9), "Alice");
        using var first = await Client.PostAsJsonAsync("/api/bookings", body);
        Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        using var second = await Client.PostAsJsonAsync("/api/bookings", body with { GuestName = "Bob" });

        Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task Create_SlotOutsideWindows_Returns400()
    {
        var typeId = await TestApi.CreateMeetingTypeAsync(Client);
        await TestApi.CreateWindowAsync(Client, TestApi.TomorrowAt(9), TestApi.TomorrowAt(12));

        using var response = await Client.PostAsJsonAsync(
            "/api/bookings",
            new BookingCreateRequest(typeId, TestApi.TomorrowAt(15), "Alice"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Create_UnalignedTime_Returns400()
    {
        var typeId = await TestApi.CreateMeetingTypeAsync(Client);
        await TestApi.CreateWindowAsync(Client, TestApi.TomorrowAt(9), TestApi.TomorrowAt(12));

        using var response = await Client.PostAsJsonAsync(
            "/api/bookings",
            new BookingCreateRequest(typeId, TestApi.TomorrowAt(9).AddMinutes(15), "Alice"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task GetSlots_HidesSlotsConflictingWithBookingOfAnotherType()
    {
        var shortTypeId = await TestApi.CreateMeetingTypeAsync(Client, durationMinutes: 45, name: "Short");
        var longTypeId = await TestApi.CreateMeetingTypeAsync(Client, durationMinutes: 60, name: "Long");
        await TestApi.CreateWindowAsync(Client, TestApi.TomorrowAt(9), TestApi.TomorrowAt(12));
        using var bookingResponse = await Client.PostAsJsonAsync(
            "/api/bookings",
            new BookingCreateRequest(shortTypeId, TestApi.TomorrowAt(9), "Alice"));
        Assert.That(bookingResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var slots = await Client.GetFromJsonAsync<List<DateTime>>($"/api/meeting-types/{longTypeId}/slots");

        // 60-minute slots in a 9:00-12:00 window are 9:00, 10:00, 11:00; the 9:00-9:45 booking hides only 9:00.
        Assert.That(slots, Is.EqualTo(new[] { TestApi.TomorrowAt(10), TestApi.TomorrowAt(11) }));
    }

    [Test]
    public async Task Upcoming_WithoutToken_Returns401()
    {
        using var response = await Client.GetAsync("/api/bookings/upcoming");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Upcoming_ListsFutureBookingsSortedByStart()
    {
        var typeId = await TestApi.CreateMeetingTypeAsync(Client);
        await TestApi.CreateWindowAsync(Client, TestApi.TomorrowAt(9), TestApi.TomorrowAt(12));
        await BookAsync(typeId, TestApi.TomorrowAt(10), "Bob");
        await BookAsync(typeId, TestApi.TomorrowAt(9), "Alice");

        using var response = await Client.SendAsync(TestApi.OwnerRequest(HttpMethod.Get, "/api/bookings/upcoming"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var upcoming = await response.Content.ReadFromJsonAsync<List<BookingDto>>();
        Assert.That(upcoming, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(upcoming!.Select(booking => booking.GuestName), Is.EqualTo(new[] { "Alice", "Bob" }));
            Assert.That(upcoming[0].MeetingTypeName, Is.EqualTo("Consulting"));
        });
    }

    private async Task BookAsync(int typeId, DateTime startUtc, string guestName)
    {
        using var response = await Client.PostAsJsonAsync("/api/bookings", new BookingCreateRequest(typeId, startUtc, guestName));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }
}
