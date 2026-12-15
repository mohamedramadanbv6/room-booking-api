namespace RoomBooking.Api.Domain;

/// <summary>
/// A reservation of one room for one half-open interval [StartsAt, EndsAt).
/// Times are stored in UTC; the API converts on the way in and out.
/// </summary>
public sealed class Booking
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public Room? Room { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Organizer { get; set; } = string.Empty;

    public DateTime StartsAt { get; set; }

    public DateTime EndsAt { get; set; }

    public DateTime CreatedAt { get; set; }
}
