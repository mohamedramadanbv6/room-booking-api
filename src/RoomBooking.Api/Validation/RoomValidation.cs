using RoomBooking.Api.Contracts;

namespace RoomBooking.Api.Validation;

internal static class RoomValidation
{
    internal const int NameMaxLength = 100;

    internal static Dictionary<string, string[]> Validate(CreateRoomRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            errors["name"] = ["Name is required."];
        }
        else if (request.Name.Trim().Length > NameMaxLength)
        {
            errors["name"] = [$"Name must be {NameMaxLength} characters or fewer."];
        }

        if (request.Capacity <= 0)
        {
            errors["capacity"] = ["Capacity must be greater than zero."];
        }

        return errors;
    }
}
