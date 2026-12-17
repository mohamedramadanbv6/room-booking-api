using RoomBooking.Application.Common;
using RoomBooking.Application.Rooms;

namespace RoomBooking.Application.Tests;

public sealed class RoomServiceTests
{
    private readonly FakeRoomRepository _rooms = new();
    private readonly RoomService _service;

    public RoomServiceTests()
    {
        _service = new RoomService(_rooms);
    }

    [Fact]
    public async Task CreateAsync_TrimsTheName()
    {
        var result = await _service.CreateAsync(new CreateRoomCommand("  Atrium  ", 20), CancellationToken.None);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal("Atrium", result.Value.Name);
    }

    [Fact]
    public async Task CreateAsync_WithADuplicateName_ReportsTheErrorOnName()
    {
        await _service.CreateAsync(new CreateRoomCommand("Studio", 4), CancellationToken.None);

        var result = await _service.CreateAsync(new CreateRoomCommand("Studio", 2), CancellationToken.None);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal("name", Assert.Single(result.ValidationErrors).Field);
    }

    [Fact]
    public async Task CreateAsync_WithAZeroCapacity_ReportsTheErrorOnCapacity()
    {
        var result = await _service.CreateAsync(new CreateRoomCommand("Garage", 0), CancellationToken.None);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal("capacity", Assert.Single(result.ValidationErrors).Field);
    }
}
