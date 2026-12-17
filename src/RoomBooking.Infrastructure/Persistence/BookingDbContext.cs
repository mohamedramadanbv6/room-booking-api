using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RoomBooking.Domain;

namespace RoomBooking.Infrastructure.Persistence;

/// <summary>
/// The Entity Framework mapping. Everything the database cares about lives here,
/// so the domain entities stay plain classes with no attributes.
/// </summary>
public sealed class BookingDbContext(DbContextOptions<BookingDbContext> options) : DbContext(options)
{
    public DbSet<Room> Rooms => Set<Room>();

    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<Room>(room =>
        {
            room.Property(r => r.Name).IsRequired().HasMaxLength(100);
            room.HasIndex(r => r.Name).IsUnique();
        });

        modelBuilder.Entity<Booking>(booking =>
        {
            booking.Property(b => b.Title).IsRequired().HasMaxLength(200);
            booking.Property(b => b.Organizer).IsRequired().HasMaxLength(100);

            // Booking has no navigation property on purpose, so the relationship
            // is declared from this side only.
            booking.HasOne<Room>()
                .WithMany()
                .HasForeignKey(b => b.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            // The overlap check filters on room plus the two time bounds, so that
            // is the index SQLite gets to use.
            booking.HasIndex(b => new { b.RoomId, b.StartsAt, b.EndsAt });

            // SQLite has no date/time type: it stores the values as text and hands
            // them back with Kind.Unspecified. Without this converter, converting a
            // stored value to DateTimeOffset would assume the server's local offset
            // and shift every time by the host's timezone.
            var utc = new ValueConverter<DateTime, DateTime>(
                toDatabase => toDatabase.ToUniversalTime(),
                fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc));

            booking.Property(b => b.StartsAt).HasConversion(utc);
            booking.Property(b => b.EndsAt).HasConversion(utc);
            booking.Property(b => b.CreatedAt).HasConversion(utc);
        });
    }
}
