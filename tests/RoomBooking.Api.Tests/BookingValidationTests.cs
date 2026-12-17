using System.Net;
using System.Net.Http.Json;
using RoomBooking.Api.Contracts;

namespace RoomBooking.Api.Tests;

public sealed class BookingValidationTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task EndBeforeStart_IsRejected()
    {
        var room = await CreateRoomAsync();

        var response = await PostBookingAsync(room.Id, At(5, 10), At(5, 9));

        await AssertValidationError(response, "endsAt");
    }

    [Fact]
    public async Task EndEqualToStart_IsRejected()
    {
        var room = await CreateRoomAsync();

        var response = await PostBookingAsync(room.Id, At(6, 10), At(6, 10));

        await AssertValidationError(response, "endsAt");
    }

    [Fact]
    public async Task MissingTitle_IsRejected()
    {
        var room = await CreateRoomAsync();

        var response = await PostBookingAsync(room.Id, At(7, 9), At(7, 10), title: "   ");

        await AssertValidationError(response, "title");
    }

    [Fact]
    public async Task MissingOrganizer_IsRejected()
    {
        var room = await CreateRoomAsync();

        var response = await PostBookingAsync(room.Id, At(8, 9), At(8, 10), organizer: string.Empty);

        await AssertValidationError(response, "organizer");
    }

    [Fact]
    public async Task UnknownRoom_IsRejected()
    {
        var response = await PostBookingAsync(424242, At(9, 9), At(9, 10));

        await AssertValidationError(response, "roomId");
    }

    [Fact]
    public async Task InvalidBooking_IsNotSaved()
    {
        var room = await CreateRoomAsync();

        var response = await PostBookingAsync(room.Id, At(10, 10), At(10, 9));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var bookings = await ListBookingsAsync(room.Id);
        Assert.Empty(bookings);
    }

    [Fact]
    public async Task RoomWithoutName_IsRejected()
    {
        var response = await Client.PostAsJsonAsync("/rooms", new CreateRoomRequest(" ", 4));

        await AssertValidationError(response, "name");
    }

    [Fact]
    public async Task RoomWithNonPositiveCapacity_IsRejected()
    {
        var response = await Client.PostAsJsonAsync("/rooms", new CreateRoomRequest("Garage", 0));

        await AssertValidationError(response, "capacity");
    }

    [Fact]
    public async Task RoomWithDuplicateName_IsRejected()
    {
        await CreateRoomAsync("Studio");

        var response = await Client.PostAsJsonAsync("/rooms", new CreateRoomRequest("Studio", 2));

        await AssertValidationError(response, "name");
    }

    private static async Task AssertValidationError(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDocument>();
        Assert.NotNull(problem);
        Assert.NotNull(problem.Errors);
        Assert.True(
            problem.Errors.ContainsKey(field),
            $"Expected a validation error for '{field}', got: {string.Join(", ", problem.Errors.Keys)}");
    }

    private sealed record ValidationProblemDocument(
        string? Title,
        int? Status,
        Dictionary<string, string[]>? Errors);
}
