namespace RoomBooking.Api.Contracts;

/// <summary>Body of POST /rooms. Name is nullable so a missing field reads as a validation error.</summary>
public sealed record CreateRoomRequest(string? Name, int Capacity);

public sealed record RoomResponse(int Id, string Name, int Capacity);
