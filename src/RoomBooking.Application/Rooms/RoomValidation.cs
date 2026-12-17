using RoomBooking.Application.Common;

namespace RoomBooking.Application.Rooms;

/// <summary>
/// Shape checks on a new room: everything that can be decided without touching
/// the database. A duplicate name needs the database, so it is checked in
/// <see cref="RoomService"/> and reported through the same field.
/// </summary>
public static class RoomValidation
{
    public const int NameMaxLength = 100;

    public static IReadOnlyList<ValidationError> Validate(CreateRoomCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(command.Name))
        {
            errors.Add(new ValidationError("name", "Name is required."));
        }
        else if (command.Name.Trim().Length > NameMaxLength)
        {
            errors.Add(new ValidationError("name", $"Name must be {NameMaxLength} characters or fewer."));
        }

        if (command.Capacity <= 0)
        {
            errors.Add(new ValidationError("capacity", "Capacity must be greater than zero."));
        }

        return errors;
    }
}
