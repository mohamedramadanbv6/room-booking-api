using RoomBooking.Application.Bookings;
using RoomBooking.Domain;

namespace RoomBooking.Application.Abstractions;

public interface IBookingRepository
{
    Task<IReadOnlyList<BookingDto>> ListAsync(BookingQuery query, CancellationToken cancellationToken);

    Task<BookingDto?> FindAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// The first booking of <paramref name="roomId"/> that overlaps the interval,
    /// or <c>null</c> when the slot is free.
    /// </summary>
    /// <remarks>
    /// Two intervals clash when each starts before the other ends, and intervals
    /// are half open: 09:00-10:00 and 10:00-11:00 do not clash. The rule is
    /// written once, in the SQL behind this method, because the answer has to
    /// come from the database and not from a list loaded into memory.
    /// </remarks>
    Task<Booking?> FindConflictingAsync(int roomId, DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken);

    Task AddAsync(Booking booking, CancellationToken cancellationToken);

    /// <summary>Removes the booking. Returns <c>false</c> when it does not exist.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
