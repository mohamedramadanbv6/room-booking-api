namespace RoomBooking.Application.Bookings;

/// <summary>
/// Everything POST /bookings needs. Times arrive as ISO 8601 with any offset and
/// are converted to UTC by <see cref="BookingService"/>.
/// </summary>
public sealed record CreateBookingCommand(
    int RoomId,
    string? Title,
    string? Organizer,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
