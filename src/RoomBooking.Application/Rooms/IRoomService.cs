using RoomBooking.Application.Common;

namespace RoomBooking.Application.Rooms;

/// <summary>The room use cases. One interface, so the API layer depends on the contract and not on the class.</summary>
public interface IRoomService
{
    Task<IReadOnlyList<RoomDto>> ListAsync(CancellationToken cancellationToken);

    Task<RoomDto?> GetAsync(int id, CancellationToken cancellationToken);

    Task<Result<RoomDto>> CreateAsync(CreateRoomCommand command, CancellationToken cancellationToken);
}
