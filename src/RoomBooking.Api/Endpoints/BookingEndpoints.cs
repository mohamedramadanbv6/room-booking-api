using RoomBooking.Api.Contracts;
using RoomBooking.Api.Http;
using RoomBooking.Application.Bookings;

namespace RoomBooking.Api.Endpoints;

internal static class BookingEndpoints
{
    /// <summary>
    /// The title a client sees when a slot is taken. It is a sentence about the
    /// outcome, not about the database, because the caller has to show it to a person.
    /// </summary>
    private const string OverlapTitle = "Booking overlaps an existing booking";

    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var bookings = app.MapGroup("/bookings");

        bookings.MapGet("/", async (
            int? roomId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            IBookingService service,
            CancellationToken cancellationToken) =>
        {
            var found = await service.ListAsync(new BookingQuery(roomId, from, to), cancellationToken);
            return Results.Ok(found.Select(booking => booking.ToResponse()).ToList());
        })
        .WithName("ListBookings");

        bookings.MapGet("/{id:int}", async (int id, IBookingService service, CancellationToken cancellationToken) =>
        {
            var booking = await service.GetAsync(id, cancellationToken);
            return booking is null ? Results.NotFound() : Results.Ok(booking.ToResponse());
        })
        .WithName("GetBooking");

        bookings.MapPost("/", async (
            CreateBookingRequest request,
            IBookingService service,
            CancellationToken cancellationToken) =>
        {
            var command = new CreateBookingCommand(
                request.RoomId,
                request.Title,
                request.Organizer,
                request.StartsAt,
                request.EndsAt);

            var result = await service.CreateAsync(command, cancellationToken);

            return result.ToHttpResult(
                booking => Results.Created($"/bookings/{booking.Id}", booking.ToResponse()),
                OverlapTitle);
        })
        .WithName("CreateBooking");

        bookings.MapDelete("/{id:int}", async (int id, IBookingService service, CancellationToken cancellationToken) =>
        {
            var cancelled = await service.CancelAsync(id, cancellationToken);
            return cancelled ? Results.NoContent() : Results.NotFound();
        })
        .WithName("CancelBooking");

        return app;
    }
}
