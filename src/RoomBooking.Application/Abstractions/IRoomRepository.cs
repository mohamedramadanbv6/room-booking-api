using RoomBooking.Application.Rooms;
using RoomBooking.Domain;

namespace RoomBooking.Application.Abstractions;

/// <summary>
/// What the application layer needs from room storage. The interface lives here,
/// the Entity Framework implementation lives in the infrastructure layer, so the
/// use cases can be tested with a fake and the database can be replaced without
/// touching them.
/// </summary>
public interface IRoomRepository
{
    Task<IReadOnlyList<RoomDto>> ListAsync(CancellationToken cancellationToken);

    Task<RoomDto?> FindAsync(int id, CancellationToken cancellationToken);

    Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken);

    Task AddAsync(Room room, CancellationToken cancellationToken);
}
