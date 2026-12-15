using RoomBooking.Api.Contracts;

namespace RoomBooking.Api.Validation;

/// <summary>
/// Shape checks on a booking request: everything that can be decided without
/// touching the database. Room existence and overlap are checked in the endpoint.
/// </summary>
internal static class BookingValidation
{
    internal const int TitleMaxLength = 200;
    internal const int OrganizerMaxLength = 100;

    internal static Dictionary<string, string[]> Validate(CreateBookingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            errors["title"] = ["Title is required."];
        }
        else if (request.Title.Trim().Length > TitleMaxLength)
        {
            errors["title"] = [$"Title must be {TitleMaxLength} characters or fewer."];
        }

        if (string.IsNullOrWhiteSpace(request.Organizer))
        {
            errors["organizer"] = ["Organizer is required."];
        }
        else if (request.Organizer.Trim().Length > OrganizerMaxLength)
        {
            errors["organizer"] = [$"Organizer must be {OrganizerMaxLength} characters or fewer."];
        }

        if (request.StartsAt == default)
        {
            errors["startsAt"] = ["StartsAt is required, as ISO 8601 (for example 2026-01-20T09:00:00Z)."];
        }

        if (request.EndsAt == default)
        {
            errors["endsAt"] = ["EndsAt is required, as ISO 8601 (for example 2026-01-20T10:00:00Z)."];
        }
        else if (request.StartsAt != default && request.EndsAt <= request.StartsAt)
        {
            errors["endsAt"] = ["EndsAt must be after StartsAt."];
        }

        return errors;
    }
}
