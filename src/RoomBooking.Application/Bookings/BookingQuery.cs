namespace RoomBooking.Application.Bookings;

/// <summary>Filters for GET /bookings. Every part is optional.</summary>
public sealed record BookingQuery(int? RoomId, DateTimeOffset? From, DateTimeOffset? To);
