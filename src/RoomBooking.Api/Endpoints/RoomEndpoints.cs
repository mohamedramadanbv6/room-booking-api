using RoomBooking.Api.Contracts;
using RoomBooking.Api.Http;
using RoomBooking.Application.Rooms;

namespace RoomBooking.Api.Endpoints;

/// <summary>
/// HTTP in, HTTP out. Every endpoint does the same three things: turn the request
/// into a command, call one use case, and turn the result into a response.
/// </summary>
internal static class RoomEndpoints
{
    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder app)
    {
        var rooms = app.MapGroup("/rooms");

        rooms.MapGet("/", async (IRoomService service, CancellationToken cancellationToken) =>
        {
            var all = await service.ListAsync(cancellationToken);
            return Results.Ok(all.Select(room => room.ToResponse()).ToList());
        })
        .WithName("ListRooms");

        rooms.MapGet("/{id:int}", async (int id, IRoomService service, CancellationToken cancellationToken) =>
        {
            var room = await service.GetAsync(id, cancellationToken);
            return room is null ? Results.NotFound() : Results.Ok(room.ToResponse());
        })
        .WithName("GetRoom");

        rooms.MapPost("/", async (
            CreateRoomRequest request,
            IRoomService service,
            CancellationToken cancellationToken) =>
        {
            var command = new CreateRoomCommand(request.Name, request.Capacity);
            var result = await service.CreateAsync(command, cancellationToken);

            return result.ToHttpResult(
                room => Results.Created($"/rooms/{room.Id}", room.ToResponse()),
                conflictTitle: "The room could not be created");
        })
        .WithName("CreateRoom");

        return app;
    }
}
