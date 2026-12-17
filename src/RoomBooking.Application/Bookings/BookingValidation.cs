using RoomBooking.Application.Common;

namespace RoomBooking.Application.Bookings;

/// <summary>
/// Shape checks on a booking request: everything that can be decided without
/// touching the database. Room existence and the overlap rule are checked in
/// <see cref="BookingService"/>, because both need the database.
/// </summary>
public static class BookingValidation
{
    public const int TitleMaxLength = 200;
    public const int OrganizerMaxLength = 100;

    public static IReadOnlyList<ValidationError> Validate(CreateBookingCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(command.Title))
        {
            errors.Add(new ValidationError("title", "Title is required."));
        }
        else if (command.Title.Trim().Length > TitleMaxLength)
        {
            errors.Add(new ValidationError("title", $"Title must be {TitleMaxLength} characters or fewer."));
        }

        if (string.IsNullOrWhiteSpace(command.Organizer))
        {
            errors.Add(new ValidationError("organizer", "Organizer is required."));
        }
        else if (command.Organizer.Trim().Length > OrganizerMaxLength)
        {
            errors.Add(new ValidationError("organizer", $"Organizer must be {OrganizerMaxLength} characters or fewer."));
        }

        if (command.StartsAt == default)
        {
            errors.Add(new ValidationError("startsAt", "StartsAt is required, as ISO 8601 (for example 2026-01-20T09:00:00Z)."));
        }

        if (command.EndsAt == default)
        {
            errors.Add(new ValidationError("endsAt", "EndsAt is required, as ISO 8601 (for example 2026-01-20T10:00:00Z)."));
        }
        else if (command.StartsAt != default && command.EndsAt <= command.StartsAt)
        {
            errors.Add(new ValidationError("endsAt", "EndsAt must be after StartsAt."));
        }

        return errors;
    }
}
