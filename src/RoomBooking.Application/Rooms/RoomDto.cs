namespace RoomBooking.Application.Rooms;

/// <summary>
/// A room as the application layer hands it on. Reads are projections: the
/// repository returns this shape directly instead of loading a <c>Room</c> entity
/// the caller would immediately copy, because the query can do that copy in SQL.
/// </summary>
public sealed record RoomDto(int Id, string Name, int Capacity);
