namespace RoomBooking.Domain;

/// <summary>
/// A reservation of one room for one half-open interval [StartsAt, EndsAt).
/// Times are stored in UTC; the API converts on the way in and out.
/// </summary>
/// <remarks>
/// This type has no navigation property and no database attributes on purpose:
/// the domain does not know that Entity Framework or SQLite exist. The mapping
/// lives in <c>RoomBooking.Infrastructure.Persistence</c>.
/// </remarks>
public sealed class Booking
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Organizer { get; set; } = string.Empty;

    public DateTime StartsAt { get; set; }

    public DateTime EndsAt { get; set; }

    public DateTime CreatedAt { get; set; }
}
