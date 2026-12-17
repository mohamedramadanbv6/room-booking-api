using System.Globalization;
using RoomBooking.Application.Abstractions;
using RoomBooking.Application.Common;
using RoomBooking.Domain;

namespace RoomBooking.Application.Bookings;

/// <summary>
/// The booking use case: check the shape of the request, check the room exists,
/// check the slot is free, then save. No HTTP and no database type appears here,
/// which is why these rules can be tested without a server.
/// </summary>
public sealed class BookingService(IBookingRepository bookings, IRoomRepository rooms, TimeProvider clock)
    : IBookingService
{
    public Task<IReadOnlyList<BookingDto>> ListAsync(BookingQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return bookings.ListAsync(query, cancellationToken);
    }

    public Task<BookingDto?> GetAsync(int id, CancellationToken cancellationToken) =>
        bookings.FindAsync(id, cancellationToken);

    public async Task<Result<BookingDto>> CreateAsync(CreateBookingCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var errors = BookingValidation.Validate(command);
        if (errors.Count > 0)
        {
            return Result.Invalid<BookingDto>(errors);
        }

        var room = await rooms.FindAsync(command.RoomId, cancellationToken);
        if (room is null)
        {
            return Result.Invalid<BookingDto>("roomId", $"Room {command.RoomId} does not exist.");
        }

        var startsAt = command.StartsAt.UtcDateTime;
        var endsAt = command.EndsAt.UtcDateTime;

        var conflict = await bookings.FindConflictingAsync(command.RoomId, startsAt, endsAt, cancellationToken);
        if (conflict is not null)
        {
            var detail = string.Create(
                CultureInfo.InvariantCulture,
                $"Room {command.RoomId} is already booked from {conflict.StartsAt:O} to {conflict.EndsAt:O}.");

            return Result.Conflict<BookingDto>(detail);
        }

        var booking = new Booking
        {
            RoomId = room.Id,
            Title = command.Title!.Trim(),
            Organizer = command.Organizer!.Trim(),
            StartsAt = startsAt,
            EndsAt = endsAt,
            CreatedAt = clock.GetUtcNow().UtcDateTime,
        };

        await bookings.AddAsync(booking, cancellationToken);

        return Result.Success(new BookingDto(
            booking.Id,
            booking.RoomId,
            room.Name,
            booking.Title,
            booking.Organizer,
            booking.StartsAt,
            booking.EndsAt));
    }

    public Task<bool> CancelAsync(int id, CancellationToken cancellationToken) =>
        bookings.DeleteAsync(id, cancellationToken);
}
