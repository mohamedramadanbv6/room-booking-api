namespace RoomBooking.Application.Rooms;

/// <summary>
/// Everything POST /rooms needs, in the application layer's own words.
/// <c>Name</c> is nullable on purpose: a missing field has to come back as a
/// validation error, not as a binding failure before the use case runs.
/// </summary>
public sealed record CreateRoomCommand(string? Name, int Capacity);
