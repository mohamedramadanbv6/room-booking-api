using RoomBooking.Application.Abstractions;

namespace RoomBooking.Infrastructure.Persistence;

internal sealed class DatabaseProbe(BookingDbContext db) : IDatabaseProbe
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        db.Database.CanConnectAsync(cancellationToken);
}
