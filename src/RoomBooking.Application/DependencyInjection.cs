using Microsoft.Extensions.DependencyInjection;
using RoomBooking.Application.Bookings;
using RoomBooking.Application.Rooms;

namespace RoomBooking.Application;

/// <summary>Registers the use cases. The API calls this one line and knows nothing else about them.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IBookingService, BookingService>();

        return services;
    }
}
