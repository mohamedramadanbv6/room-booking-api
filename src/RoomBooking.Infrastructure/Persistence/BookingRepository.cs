using Microsoft.EntityFrameworkCore;
using RoomBooking.Application.Abstractions;
using RoomBooking.Application.Bookings;
using RoomBooking.Domain;

namespace RoomBooking.Infrastructure.Persistence;

internal sealed class BookingRepository(BookingDbContext db) : IBookingRepository
{
    public async Task<IReadOnlyList<BookingDto>> ListAsync(BookingQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var bookings = db.Bookings.AsNoTracking();

        if (query.RoomId is not null)
        {
            bookings = bookings.Where(b => b.RoomId == query.RoomId);
        }

        // Same half-open rule as the overlap check: a booking counts as in the
        // window when it actually covers part of it.
        if (query.From is not null)
        {
            var fromUtc = query.From.Value.UtcDateTime;
            bookings = bookings.Where(b => b.EndsAt > fromUtc);
        }

        if (query.To is not null)
        {
            var toUtc = query.To.Value.UtcDateTime;
            bookings = bookings.Where(b => b.StartsAt < toUtc);
        }

        // Query syntax keeps the ordering on the booking's own column. Ordering
        // after the projection would ask SQLite to order by a whole DTO, which it
        // cannot do, and Entity Framework says so at run time.
        var rows = from booking in bookings
                   join room in db.Rooms on booking.RoomId equals room.Id
                   orderby booking.StartsAt
                   select new BookingDto(
                       booking.Id,
                       booking.RoomId,
                       room.Name,
                       booking.Title,
                       booking.Organizer,
                       booking.StartsAt,
                       booking.EndsAt);

        return await rows.ToListAsync(cancellationToken);
    }

    public Task<BookingDto?> FindAsync(int id, CancellationToken cancellationToken) =>
        (from booking in db.Bookings.AsNoTracking()
         join room in db.Rooms on booking.RoomId equals room.Id
         where booking.Id == id
         select new BookingDto(
             booking.Id,
             booking.RoomId,
             room.Name,
             booking.Title,
             booking.Organizer,
             booking.StartsAt,
             booking.EndsAt))
        .FirstOrDefaultAsync(cancellationToken);

    public Task<Booking?> FindConflictingAsync(
        int roomId,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        CancellationToken cancellationToken) =>
        db.Bookings
            .AsNoTracking()
            // Each interval starts before the other ends, so back-to-back slots
            // (10:00-11:00 after 09:00-10:00) are not a clash.
            .Where(b => b.RoomId == roomId && b.StartsAt < endsAtUtc && startsAtUtc < b.EndsAt)
            .OrderBy(b => b.StartsAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddAsync(Booking booking, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(booking);

        db.Bookings.Add(booking);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (booking is null)
        {
            return false;
        }

        db.Bookings.Remove(booking);
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }
}
