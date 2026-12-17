using RoomBooking.Application.Abstractions;
using RoomBooking.Application.Bookings;
using RoomBooking.Application.Rooms;
using RoomBooking.Domain;

namespace RoomBooking.Application.Tests;

/// <summary>
/// An in-memory room store. It exists so the use cases can be tested without a
/// database, a server or a container: that is the point of keeping the rules in
/// the application layer.
/// </summary>
internal sealed class FakeRoomRepository : IRoomRepository
{
    private readonly List<Room> _rooms = [];

    public Task<IReadOnlyList<RoomDto>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RoomDto>>(
            _rooms.OrderBy(room => room.Name).Select(ToDto).ToList());

    public Task<RoomDto?> FindAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(_rooms.Where(room => room.Id == id).Select(ToDto).FirstOrDefault());

    public Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken) =>
        Task.FromResult(_rooms.Any(room => room.Name == name));

    public Task AddAsync(Room room, CancellationToken cancellationToken)
    {
        room.Id = _rooms.Count + 1;
        _rooms.Add(room);
        return Task.CompletedTask;
    }

    private static RoomDto ToDto(Room room) => new(room.Id, room.Name, room.Capacity);
}

/// <summary>
/// An in-memory booking store. The overlap check repeats the rule the SQL
/// implementation uses (each interval starts before the other ends), so the test
/// exercises the same logic the database does.
/// </summary>
internal sealed class FakeBookingRepository(FakeRoomRepository rooms) : IBookingRepository
{
    private readonly List<Booking> _bookings = [];

    public Task<IReadOnlyList<BookingDto>> ListAsync(BookingQuery query, CancellationToken cancellationToken)
    {
        var found = _bookings
            .Where(booking => query.RoomId is null || booking.RoomId == query.RoomId)
            .OrderBy(booking => booking.StartsAt)
            .Select(ToDto)
            .ToList();

        return Task.FromResult<IReadOnlyList<BookingDto>>(found);
    }

    public Task<BookingDto?> FindAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(_bookings.Where(booking => booking.Id == id).Select(ToDto).FirstOrDefault());

    public Task<Booking?> FindConflictingAsync(
        int roomId,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        CancellationToken cancellationToken) =>
        Task.FromResult(_bookings
            .Where(booking => booking.RoomId == roomId && booking.StartsAt < endsAtUtc && startsAtUtc < booking.EndsAt)
            .OrderBy(booking => booking.StartsAt)
            .FirstOrDefault());

    public Task AddAsync(Booking booking, CancellationToken cancellationToken)
    {
        booking.Id = _bookings.Count + 1;
        _bookings.Add(booking);
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var booking = _bookings.FirstOrDefault(candidate => candidate.Id == id);
        return booking is null
            ? Task.FromResult(false)
            : Task.FromResult(_bookings.Remove(booking));
    }

    private BookingDto ToDto(Booking booking)
    {
        var room = rooms.FindAsync(booking.RoomId, CancellationToken.None).GetAwaiter().GetResult();
        return new BookingDto(
            booking.Id,
            booking.RoomId,
            room?.Name ?? string.Empty,
            booking.Title,
            booking.Organizer,
            booking.StartsAt,
            booking.EndsAt);
    }
}
