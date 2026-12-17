using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RoomBooking.Application.Abstractions;
using RoomBooking.Infrastructure.Persistence;

namespace RoomBooking.Infrastructure;

/// <summary>
/// Registers the database and the repository implementations. This is the only
/// file that mentions Entity Framework and SQLite to the rest of the application.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // The connection string comes from configuration, so Render can point the
        // same image at a different database file without a rebuild.
        var connectionString = configuration.GetConnectionString("Default") ?? "Data Source=roombooking.db";

        services.AddDbContext<BookingDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IDatabaseProbe, DatabaseProbe>();

        // A single clock for the application layer, so tests can replace it and
        // nothing has to call DateTime.UtcNow directly.
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }

    /// <summary>
    /// Creates the schema on startup so <c>dotnet run</c> works on a clean machine.
    /// A service that keeps real data would run EF Core migrations here instead.
    /// </summary>
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        await db.Database.EnsureCreatedAsync(cancellationToken);
    }
}
