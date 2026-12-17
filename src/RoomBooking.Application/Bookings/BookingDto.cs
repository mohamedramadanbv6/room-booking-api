namespace RoomBooking.Application.Bookings;

/// <summary>
/// A booking as the application layer hands it on, with the room name the client
/// shows. Times are UTC; the API layer is what adds an offset to the wire format.
/// </summary>
public sealed record BookingDto(
    int Id,
    int RoomId,
    string RoomName,
    string Title,
    string Organizer,
    DateTime StartsAt,
    DateTime EndsAt);
