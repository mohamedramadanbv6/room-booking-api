using System.Net;
using System.Net.Http.Json;
using RoomBooking.Api.Contracts;

namespace RoomBooking.Api.Tests;

/// <summary>Shared plumbing: an HTTP client over the in-memory host and a few builders.</summary>
public abstract class ApiTestBase : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    protected ApiTestBase(ApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
        Client = factory.CreateClient();
    }

    protected HttpClient Client { get; }

    /// <summary>Creates a room. Names are unique per database, so the default one is generated.</summary>
    protected async Task<RoomResponse> CreateRoomAsync(string? name = null, int capacity = 8)
    {
        var response = await Client.PostAsJsonAsync("/rooms", new CreateRoomRequest(name ?? $"Room-{Guid.NewGuid():N}", capacity));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var room = await response.Content.ReadFromJsonAsync<RoomResponse>();
        Assert.NotNull(room);
        return room;
    }

    protected Task<HttpResponseMessage> PostBookingAsync(
        int roomId,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        string title = "Sprint planning",
        string organizer = "mohamed")
    {
        return Client.PostAsJsonAsync(
            "/bookings",
            new CreateBookingRequest(roomId, title, organizer, startsAt, endsAt));
    }

    protected async Task<BookingResponse> CreateBookingAsync(
        int roomId,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt)
    {
        var response = await PostBookingAsync(roomId, startsAt, endsAt);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.NotNull(booking);
        return booking;
    }

    protected async Task<List<BookingResponse>> ListBookingsAsync(int roomId)
    {
        var bookings = await Client.GetFromJsonAsync<List<BookingResponse>>($"/bookings?roomId={roomId}");
        Assert.NotNull(bookings);
        return bookings;
    }

    protected static DateTimeOffset At(int day, int hour, int minute = 0) =>
        new(2027, 1, day, hour, minute, 0, TimeSpan.Zero);
}
