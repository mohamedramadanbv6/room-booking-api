using RoomBooking.Application.Abstractions;
using RoomBooking.Application.Common;
using RoomBooking.Domain;

namespace RoomBooking.Application.Rooms;

public sealed class RoomService(IRoomRepository rooms) : IRoomService
{
    public Task<IReadOnlyList<RoomDto>> ListAsync(CancellationToken cancellationToken) =>
        rooms.ListAsync(cancellationToken);

    public Task<RoomDto?> GetAsync(int id, CancellationToken cancellationToken) =>
        rooms.FindAsync(id, cancellationToken);

    public async Task<Result<RoomDto>> CreateAsync(CreateRoomCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var errors = RoomValidation.Validate(command);
        if (errors.Count > 0)
        {
            return Result.Invalid<RoomDto>(errors);
        }

        var name = command.Name!.Trim();
        if (await rooms.NameExistsAsync(name, cancellationToken))
        {
            return Result.Invalid<RoomDto>("name", "A room with this name already exists.");
        }

        var room = new Room { Name = name, Capacity = command.Capacity };
        await rooms.AddAsync(room, cancellationToken);

        return Result.Success(new RoomDto(room.Id, room.Name, room.Capacity));
    }
}
