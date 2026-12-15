using RoomBooking.Api.Data;

namespace RoomBooking.Api.Endpoints;

internal static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", async (BookingDbContext db, CancellationToken cancellationToken) =>
        {
            var databaseReachable = await db.Database.CanConnectAsync(cancellationToken);
            return databaseReachable
                ? Results.Ok(new HealthResponse("ok"))
                : Results.Json(new HealthResponse("unhealthy"), statusCode: StatusCodes.Status503ServiceUnavailable);
        })
        .WithName("GetHealth");

        // The pipeline reads this after a deploy to confirm the live container is
        // running the commit it just pushed. Render sets RENDER_GIT_COMMIT.
        app.MapGet("/version", () =>
        {
            var commit = Environment.GetEnvironmentVariable("GIT_COMMIT")
                ?? Environment.GetEnvironmentVariable("RENDER_GIT_COMMIT")
                ?? "unknown";
            return Results.Ok(new VersionResponse(commit));
        })
        .WithName("GetVersion");

        return app;
    }

    internal sealed record HealthResponse(string Status);

    internal sealed record VersionResponse(string Commit);
}
