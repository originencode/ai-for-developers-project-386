using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Calendar.WebApi.Endpoints;

namespace Calendar.Tests.Api;

[TestFixture]
public sealed class MeetingTypesApiTests : ApiFixture
{
    [Test]
    public async Task List_WithoutToken_Returns200()
    {
        using var response = await Client.GetAsync("/api/meeting-types");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Create_WithoutToken_Returns401()
    {
        using var response = await Client.PostAsJsonAsync(
            "/api/meeting-types",
            new MeetingTypeUpsertRequest("Consulting", null, 30));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Create_WithWrongToken_Returns401()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/meeting-types");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "wrong-token");
        request.Content = JsonContent.Create(new MeetingTypeUpsertRequest("Consulting", null, 30));

        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Create_WithDurationOutsideAllowedSet_Returns400()
    {
        using var response = await Client.SendAsync(TestApi.OwnerRequest(
            HttpMethod.Post,
            "/api/meeting-types",
            new MeetingTypeUpsertRequest("Consulting", null, 7)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Delete_WithoutBookings_Returns204()
    {
        var typeId = await TestApi.CreateMeetingTypeAsync(Client);

        using var response = await Client.SendAsync(TestApi.OwnerRequest(HttpMethod.Delete, $"/api/meeting-types/{typeId}"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    [Test]
    public async Task Delete_WithBookings_Returns409()
    {
        var typeId = await TestApi.CreateMeetingTypeAsync(Client);
        await TestApi.CreateWindowAsync(Client, TestApi.TomorrowAt(9), TestApi.TomorrowAt(12));
        using var bookingResponse = await Client.PostAsJsonAsync(
            "/api/bookings",
            new BookingCreateRequest(typeId, TestApi.TomorrowAt(9), "Alice"));
        Assert.That(bookingResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        using var response = await Client.SendAsync(TestApi.OwnerRequest(HttpMethod.Delete, $"/api/meeting-types/{typeId}"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task Update_DoesNotChangeExistingBookingDuration()
    {
        var typeId = await TestApi.CreateMeetingTypeAsync(Client, durationMinutes: 45);
        await TestApi.CreateWindowAsync(Client, TestApi.TomorrowAt(9), TestApi.TomorrowAt(12));
        using var bookingResponse = await Client.PostAsJsonAsync(
            "/api/bookings",
            new BookingCreateRequest(typeId, TestApi.TomorrowAt(9), "Alice"));
        Assert.That(bookingResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        using var updateResponse = await Client.SendAsync(TestApi.OwnerRequest(
            HttpMethod.Put,
            $"/api/meeting-types/{typeId}",
            new MeetingTypeUpsertRequest("Consulting", null, 60)));
        Assert.That(updateResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var upcomingResponse = await Client.SendAsync(TestApi.OwnerRequest(HttpMethod.Get, "/api/bookings/upcoming"));
        var upcoming = await upcomingResponse.Content.ReadFromJsonAsync<List<BookingDto>>();
        Assert.That(upcoming, Is.Not.Null);
        Assert.That(upcoming![0].DurationMinutes, Is.EqualTo(45));
    }
}
