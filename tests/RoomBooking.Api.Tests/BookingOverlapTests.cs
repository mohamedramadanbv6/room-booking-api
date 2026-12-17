using System.Globalization;
using System.Net;
using System.Net.Http.Json;

namespace RoomBooking.Api.Tests;

/// <summary>The rule the whole service exists for: one room, one booking per time slot.</summary>
public sealed class BookingOverlapTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task OverlappingBooking_IsRejectedWithConflict()
    {
        var room = await CreateRoomAsync();
        await CreateBookingAsync(room.Id, At(20, 9), At(20, 10));

        var response = await PostBookingAsync(room.Id, At(20, 9, 30), At(20, 10, 30));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task BookingThatStartsWhenAnotherEnds_IsAccepted()
    {
        var room = await CreateRoomAsync();
        await CreateBookingAsync(room.Id, At(21, 9), At(21, 10));

        var response = await PostBookingAsync(room.Id, At(21, 10), At(21, 11));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task BookingThatEndsWhenAnotherStarts_IsAccepted()
    {
        var room = await CreateRoomAsync();
        await CreateBookingAsync(room.Id, At(22, 10), At(22, 11));

        var response = await PostBookingAsync(room.Id, At(22, 9), At(22, 10));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task BookingThatSwallowsAnExistingBooking_IsRejected()
    {
        var room = await CreateRoomAsync();
        await CreateBookingAsync(room.Id, At(23, 10), At(23, 11));

        var response = await PostBookingAsync(room.Id, At(23, 9), At(23, 12));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task BookingInsideAnExistingBooking_IsRejected()
    {
        var room = await CreateRoomAsync();
        await CreateBookingAsync(room.Id, At(24, 9), At(24, 12));

        var response = await PostBookingAsync(room.Id, At(24, 10), At(24, 11));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task SameTimeInADifferentRoom_IsAccepted()
    {
        var first = await CreateRoomAsync("Boardroom");
        var second = await CreateRoomAsync("Huddle room", 3);

        await CreateBookingAsync(first.Id, At(25, 9), At(25, 10));

        var response = await PostBookingAsync(second.Id, At(25, 9), At(25, 10));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task RejectedOverlap_IsNotSaved()
    {
        var room = await CreateRoomAsync();
        await CreateBookingAsync(room.Id, At(26, 9), At(26, 10));

        var rejected = await PostBookingAsync(room.Id, At(26, 9, 15), At(26, 9, 45));
        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);

        var bookings = await ListBookingsAsync(room.Id);
        Assert.Single(bookings);
    }

    [Fact]
    public async Task SlotCanBeRebookedAfterTheBookingIsCancelled()
    {
        var room = await CreateRoomAsync();
        var booking = await CreateBookingAsync(room.Id, At(27, 9), At(27, 10));

        var cancelled = await Client.DeleteAsync($"/bookings/{booking.Id}");
        Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);

        var response = await PostBookingAsync(room.Id, At(27, 9), At(27, 10));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task ConflictResponse_NamesTheBookingThatIsInTheWay()
    {
        var room = await CreateRoomAsync();
        var existing = await CreateBookingAsync(room.Id, At(28, 9), At(28, 10));

        var response = await PostBookingAsync(room.Id, At(28, 9, 30), At(28, 10, 30));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDocument>();
        Assert.NotNull(problem);
        Assert.Equal("Booking overlaps an existing booking", problem.Title);
        // The detail names the booking that blocks the slot, in UTC.
        Assert.Contains(existing.StartsAt.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture), problem.Detail, StringComparison.Ordinal);
    }

    private sealed record ProblemDocument(string? Title, string? Detail, int? Status);
}
