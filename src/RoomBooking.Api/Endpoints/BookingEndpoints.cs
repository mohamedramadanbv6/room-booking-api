using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Contracts;
using RoomBooking.Api.Data;
using RoomBooking.Api.Domain;
using RoomBooking.Api.Validation;

namespace RoomBooking.Api.Endpoints;

internal static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var bookings = app.MapGroup("/bookings");

        bookings.MapGet("/", async (
            int? roomId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            BookingDbContext db,
            CancellationToken cancellationToken) =>
        {
            var query = db.Bookings.AsNoTracking();

            if (roomId is not null)
            {
                query = query.Where(b => b.RoomId == roomId);
            }

            // Same half-open rule as the overlap check: a booking counts as in the
            // window when it actually covers part of it.
            if (from is not null)
            {
                var fromUtc = from.Value.UtcDateTime;
                query = query.Where(b => b.EndsAt > fromUtc);
            }

            if (to is not null)
            {
                var toUtc = to.Value.UtcDateTime;
                query = query.Where(b => b.StartsAt < toUtc);
            }

            var found = await query
                .OrderBy(b => b.StartsAt)
                .Select(b => new BookingResponse(
                    b.Id,
                    b.RoomId,
                    b.Room!.Name,
                    b.Title,
                    b.Organizer,
                    b.StartsAt,
                    b.EndsAt))
                .ToListAsync(cancellationToken);

            return Results.Ok(found);
        })
        .WithName("ListBookings");

        bookings.MapGet("/{id:int}", async (int id, BookingDbContext db, CancellationToken cancellationToken) =>
        {
            var booking = await db.Bookings
                .AsNoTracking()
                .Include(b => b.Room)
                .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

            return booking is null
                ? Results.NotFound()
                : Results.Ok(ToResponse(booking));
        })
        .WithName("GetBooking");

        bookings.MapPost("/", async (CreateBookingRequest request, BookingDbContext db, CancellationToken cancellationToken) =>
        {
            var errors = BookingValidation.Validate(request);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var room = await db.Rooms.FirstOrDefaultAsync(r => r.Id == request.RoomId, cancellationToken);
            if (room is null)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["roomId"] = [$"Room {request.RoomId} does not exist."],
                });
            }

            var startsAt = request.StartsAt.UtcDateTime;
            var endsAt = request.EndsAt.UtcDateTime;

            // Overlap rule: two bookings of the same room clash when each starts
            // before the other ends. Intervals are half-open, so 09:00-10:00 and
            // 10:00-11:00 do not clash.
            var conflict = await db.Bookings
                .AsNoTracking()
                .Where(b => b.RoomId == request.RoomId && b.StartsAt < endsAt && startsAt < b.EndsAt)
                .OrderBy(b => b.StartsAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (conflict is not null)
            {
                return Results.Problem(
                    title: "Booking overlaps an existing booking",
                    detail: $"Room {request.RoomId} is already booked from {conflict.StartsAt:O} to {conflict.EndsAt:O}.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            var booking = new Booking
            {
                RoomId = room.Id,
                Title = request.Title!.Trim(),
                Organizer = request.Organizer!.Trim(),
                StartsAt = startsAt,
                EndsAt = endsAt,
                CreatedAt = DateTime.UtcNow,
            };

            db.Bookings.Add(booking);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/bookings/{booking.Id}", ToResponse(booking, room.Name));
        })
        .WithName("CreateBooking");

        bookings.MapDelete("/{id:int}", async (int id, BookingDbContext db, CancellationToken cancellationToken) =>
        {
            var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
            if (booking is null)
            {
                return Results.NotFound();
            }

            db.Bookings.Remove(booking);
            await db.SaveChangesAsync(cancellationToken);

            return Results.NoContent();
        })
        .WithName("CancelBooking");

        return app;
    }

    private static BookingResponse ToResponse(Booking booking, string? roomName = null) =>
        new(
            booking.Id,
            booking.RoomId,
            roomName ?? booking.Room?.Name ?? string.Empty,
            booking.Title,
            booking.Organizer,
            booking.StartsAt,
            booking.EndsAt);
}
