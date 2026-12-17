using RoomBooking.Api.Endpoints;
using RoomBooking.Application;
using RoomBooking.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Each layer registers its own services. The API decides the order and the
// hosting, and nothing else: it has no idea a database exists.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// The Angular client is served from a different origin (a Render static site, or
// localhost:4200 while developing), so the browser needs permission to call this
// API. With no CORS_ALLOWED_ORIGINS set, any origin is allowed, which is fine for
// a public demo with no cookies. The moment you add authentication with cookies,
// set Cors__AllowedOrigins to the exact list of sites allowed to call the API.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (allowedOrigins.Length == 0)
        {
            policy.AllowAnyOrigin();
        }
        else
        {
            policy.WithOrigins(allowedOrigins);
        }

        policy.AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

// This sample creates the schema on startup so `dotnet run` works on a clean
// machine with no extra tooling. A production service would use EF Core
// migrations instead; see "Decisions worth explaining" in the README.
await app.Services.InitializeDatabaseAsync();

app.UseCors();

app.MapHealthEndpoints();
app.MapRoomEndpoints();
app.MapBookingEndpoints();

await app.RunAsync();

/// <summary>Exposed so the test project can host the API in memory.</summary>
public partial class Program
{
    protected Program()
    {
    }
}
