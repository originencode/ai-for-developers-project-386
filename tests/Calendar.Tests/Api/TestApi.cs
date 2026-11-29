using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Calendar.WebApi.Endpoints;

namespace Calendar.Tests.Api;

internal static class TestApi
{
    public static HttpRequestMessage OwnerRequest(HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CalendarApiFactory.OwnerToken);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    public static async Task<int> CreateMeetingTypeAsync(HttpClient client, int durationMinutes = 30, string name = "Consulting")
    {
        using var response = await client.SendAsync(
            OwnerRequest(HttpMethod.Post, "/api/meeting-types", new MeetingTypeUpsertRequest(name, null, durationMinutes)));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var created = await response.Content.ReadFromJsonAsync<MeetingTypeDto>();
        return created!.Id;
    }

    public static async Task<int> CreateWindowAsync(HttpClient client, DateTime startUtc, DateTime endUtc)
    {
        using var response = await client.SendAsync(
            OwnerRequest(HttpMethod.Post, "/api/availability-windows", new AvailabilityWindowCreateRequest(startUtc, endUtc)));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var created = await response.Content.ReadFromJsonAsync<AvailabilityWindowDto>();
        return created!.Id;
    }

    public static DateTime TomorrowAt(int hour) => DateTime.UtcNow.Date.AddDays(1).AddHours(hour);
}
