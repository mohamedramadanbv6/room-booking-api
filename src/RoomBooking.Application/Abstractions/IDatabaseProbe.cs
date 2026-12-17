namespace RoomBooking.Application.Abstractions;

/// <summary>
/// The one question the health endpoint asks: can the database be reached?
/// It is an interface so the API does not need a reference to Entity Framework.
/// </summary>
public interface IDatabaseProbe
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
