using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Data;
using RoomBooking.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<BookingDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=roombooking.db"));

var app = builder.Build();

// This sample creates the schema on startup so `dotnet run` works on a clean
// machine with no extra tooling. A production service would use EF Core
// migrations instead; see "Decisions worth explaining" in the README.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<BookingDbContext>().Database.EnsureCreated();
}

app.MapHealthEndpoints();
app.MapRoomEndpoints();
app.MapBookingEndpoints();

app.Run();

/// <summary>Exposed so the test project can host the API in memory.</summary>
public partial class Program
{
    protected Program()
    {
    }
}
