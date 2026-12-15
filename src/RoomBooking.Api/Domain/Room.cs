namespace RoomBooking.Api.Domain;

/// <summary>
/// A bookable meeting room. The only attribute that matters to the booking rules
/// is the name, which identifies the room to a person.
/// </summary>
public sealed class Room
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Capacity { get; set; }

    public List<Booking> Bookings { get; set; } = [];
}
