using RoomBooking.Application.Common;

namespace RoomBooking.Application.Bookings;

/// <summary>The booking use cases: list, read, create, cancel.</summary>
public interface IBookingService
{
    Task<IReadOnlyList<BookingDto>> ListAsync(BookingQuery query, CancellationToken cancellationToken);

    Task<BookingDto?> GetAsync(int id, CancellationToken cancellationToken);

    Task<Result<BookingDto>> CreateAsync(CreateBookingCommand command, CancellationToken cancellationToken);

    /// <summary>Cancels a booking. Returns <c>false</c> when there is no such booking.</summary>
    Task<bool> CancelAsync(int id, CancellationToken cancellationToken);
}
