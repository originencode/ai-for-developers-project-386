using System.Net;
using System.Net.Http.Json;
using Calendar.WebApi.Endpoints;

namespace Calendar.Tests.Api;

[TestFixture]
public sealed class AvailabilityWindowsApiTests : ApiFixture
{
    [Test]
    public async Task Create_EndBeforeStart_Returns400()
    {
        using var response = await Client.SendAsync(TestApi.OwnerRequest(
            HttpMethod.Post,
            "/api/availability-windows",
            new AvailabilityWindowCreateRequest(TestApi.TomorrowAt(12), TestApi.TomorrowAt(9))));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task List_WithoutToken_Returns401()
    {
        using var response = await Client.GetAsync("/api/availability-windows");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Delete_EmptyWindow_Returns204()
    {
        var windowId = await TestApi.CreateWindowAsync(Client, TestApi.TomorrowAt(9), TestApi.TomorrowAt(12));

        using var response = await Client.SendAsync(TestApi.OwnerRequest(HttpMethod.Delete, $"/api/availability-windows/{windowId}"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    [Test]
    public async Task Delete_WithBookingInside_Returns409()
    {
        var typeId = await TestApi.CreateMeetingTypeAsync(Client);
        var windowId = await TestApi.CreateWindowAsync(Client, TestApi.TomorrowAt(9), TestApi.TomorrowAt(12));
        using var bookingResponse = await Client.PostAsJsonAsync(
            "/api/bookings",
            new BookingCreateRequest(typeId, TestApi.TomorrowAt(9), "Alice"));
        Assert.That(bookingResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        using var response = await Client.SendAsync(TestApi.OwnerRequest(HttpMethod.Delete, $"/api/availability-windows/{windowId}"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }
}
