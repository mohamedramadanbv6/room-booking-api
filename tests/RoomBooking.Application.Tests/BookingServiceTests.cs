using System.Globalization;
using RoomBooking.Application.Bookings;
using RoomBooking.Application.Common;
using RoomBooking.Domain;

namespace RoomBooking.Application.Tests;

/// <summary>
/// The booking use case on its own: no HTTP, no SQLite, no web server. These
/// tests run in milliseconds because the layers below are fakes.
/// </summary>
public sealed class BookingServiceTests
{
    private readonly FakeRoomRepository _rooms = new();
    private readonly FakeBookingRepository _bookings;
    private readonly BookingService _service;

    public BookingServiceTests()
    {
        _bookings = new FakeBookingRepository(_rooms);
        _service = new BookingService(_bookings, _rooms, TimeProvider.System);
    }

    [Fact]
    public async Task CreateAsync_ForAFreeSlot_ReturnsTheBookingWithItsRoomName()
    {
        var room = await SeedRoomAsync();

        var result = await _service.CreateAsync(
            new CreateBookingCommand(room.Id, "Sprint planning", "mohamed", At(9), At(10)),
            CancellationToken.None);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal("Boardroom", result.Value.RoomName);
        Assert.Equal("Sprint planning", result.Value.Title);
    }

    [Fact]
    public async Task CreateAsync_WhenTheSlotIsTaken_ReturnsAConflictNamingTheBookingInTheWay()
    {
        var room = await SeedRoomAsync();
        await _service.CreateAsync(
            new CreateBookingCommand(room.Id, "First", "mohamed", At(9), At(10)),
            CancellationToken.None);

        var result = await _service.CreateAsync(
            new CreateBookingCommand(room.Id, "Second", "mohamed", At(9, 30), At(10, 30)),
            CancellationToken.None);

        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.NotNull(result.ConflictDetail);
        Assert.Contains(
            At(9).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            result.ConflictDetail,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateAsync_ForAnUnknownRoom_ReportsTheErrorOnRoomId()
    {
        var result = await _service.CreateAsync(
            new CreateBookingCommand(4242, "Sprint planning", "mohamed", At(9), At(10)),
            CancellationToken.None);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal("roomId", Assert.Single(result.ValidationErrors).Field);
    }

    [Fact]
    public async Task CreateAsync_WithTheEndBeforeTheStart_ReportsTheErrorOnEndsAt()
    {
        var room = await SeedRoomAsync();

        var result = await _service.CreateAsync(
            new CreateBookingCommand(room.Id, "Sprint planning", "mohamed", At(10), At(9)),
            CancellationToken.None);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal("endsAt", Assert.Single(result.ValidationErrors).Field);
    }

    [Fact]
    public async Task CancelAsync_ForAnUnknownBooking_ReturnsFalse()
    {
        Assert.False(await _service.CancelAsync(999, CancellationToken.None));
    }

    private async Task<Room> SeedRoomAsync()
    {
        var room = new Room { Name = "Boardroom", Capacity = 8 };
        await _rooms.AddAsync(room, CancellationToken.None);
        return room;
    }

    private static DateTimeOffset At(int hour, int minute = 0) =>
        new(2027, 1, 20, hour, minute, 0, TimeSpan.Zero);
}
