namespace RoomBooking.Api.Contracts;

/// <summary>
/// Body of POST /bookings. Times are ISO 8601 and may carry any offset; the API
/// stores them in UTC.
/// </summary>
public sealed record CreateBookingRequest(
    int RoomId,
    string? Title,
    string? Organizer,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);

public sealed record BookingResponse(
    int Id,
    int RoomId,
    string RoomName,
    string Title,
    string Organizer,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
