using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Contracts;
using RoomBooking.Api.Data;
using RoomBooking.Api.Domain;
using RoomBooking.Api.Validation;

namespace RoomBooking.Api.Endpoints;

internal static class RoomEndpoints
{
    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder app)
    {
        var rooms = app.MapGroup("/rooms");

        rooms.MapGet("/", async (BookingDbContext db, CancellationToken cancellationToken) =>
        {
            var all = await db.Rooms
                .AsNoTracking()
                .OrderBy(r => r.Name)
                .Select(r => new RoomResponse(r.Id, r.Name, r.Capacity))
                .ToListAsync(cancellationToken);

            return Results.Ok(all);
        })
        .WithName("ListRooms");

        rooms.MapGet("/{id:int}", async (int id, BookingDbContext db, CancellationToken cancellationToken) =>
        {
            var room = await db.Rooms
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

            return room is null
                ? Results.NotFound()
                : Results.Ok(new RoomResponse(room.Id, room.Name, room.Capacity));
        })
        .WithName("GetRoom");

        rooms.MapPost("/", async (CreateRoomRequest request, BookingDbContext db, CancellationToken cancellationToken) =>
        {
            var errors = RoomValidation.Validate(request);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var name = request.Name!.Trim();
            if (await db.Rooms.AnyAsync(r => r.Name == name, cancellationToken))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["name"] = ["A room with this name already exists."],
                });
            }

            var room = new Room { Name = name, Capacity = request.Capacity };
            db.Rooms.Add(room);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/rooms/{room.Id}", new RoomResponse(room.Id, room.Name, room.Capacity));
        })
        .WithName("CreateRoom");

        return app;
    }
}
