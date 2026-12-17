using Microsoft.EntityFrameworkCore;
using RoomBooking.Application.Abstractions;
using RoomBooking.Application.Rooms;
using RoomBooking.Domain;

namespace RoomBooking.Infrastructure.Persistence;

internal sealed class RoomRepository(BookingDbContext db) : IRoomRepository
{
    public async Task<IReadOnlyList<RoomDto>> ListAsync(CancellationToken cancellationToken) =>
        await db.Rooms
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new RoomDto(r.Id, r.Name, r.Capacity))
            .ToListAsync(cancellationToken);

    public Task<RoomDto?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.Rooms
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RoomDto(r.Id, r.Name, r.Capacity))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken) =>
        db.Rooms.AnyAsync(r => r.Name == name, cancellationToken);

    public async Task AddAsync(Room room, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(room);

        db.Rooms.Add(room);
        await db.SaveChangesAsync(cancellationToken);
    }
}
