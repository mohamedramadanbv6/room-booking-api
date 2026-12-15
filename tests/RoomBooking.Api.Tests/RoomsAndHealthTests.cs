using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using RoomBooking.Api.Contracts;

namespace RoomBooking.Api.Tests;

public sealed class RoomsAndHealthTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await Client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthDocument>();
        Assert.NotNull(body);
        Assert.Equal("ok", body.Status);
    }

    [Fact]
    public async Task Version_IsAlwaysReadable()
    {
        var response = await Client.GetAsync("/version");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreatedRoomAppearsInTheList()
    {
        var room = await CreateRoomAsync("Atrium", 20);

        var rooms = await Client.GetFromJsonAsync<List<RoomResponse>>("/rooms");

        Assert.NotNull(rooms);
        Assert.Contains(rooms, r => r.Id == room.Id && r.Name == "Atrium" && r.Capacity == 20);
    }

    [Fact]
    public async Task UnknownRoom_ReturnsNotFound()
    {
        var response = await Client.GetAsync("/rooms/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task BookingIsReturnedWithItsRoomName()
    {
        var room = await CreateRoomAsync("Library", 6);
        var booking = await CreateBookingAsync(room.Id, At(12, 9), At(12, 10));

        var fetched = await Client.GetFromJsonAsync<BookingResponse>($"/bookings/{booking.Id}");

        Assert.NotNull(fetched);
        Assert.Equal("Library", fetched.RoomName);
        Assert.Equal("Sprint planning", fetched.Title);
    }

    [Fact]
    public async Task BookingsCanBeFilteredByTimeWindow()
    {
        var room = await CreateRoomAsync();
        await CreateBookingAsync(room.Id, At(13, 9), At(13, 10));
        await CreateBookingAsync(room.Id, At(13, 14), At(13, 15));

        // An ISO 8601 offset carries a '+', which has to be escaped in a query string.
        var from = Uri.EscapeDataString(At(13, 8).ToString("O", CultureInfo.InvariantCulture));
        var to = Uri.EscapeDataString(At(13, 11).ToString("O", CultureInfo.InvariantCulture));

        var morning = await Client.GetFromJsonAsync<List<BookingResponse>>(
            $"/bookings?roomId={room.Id}&from={from}&to={to}");

        Assert.NotNull(morning);
        Assert.Single(morning);
    }

    private sealed record HealthDocument(string? Status);
}
