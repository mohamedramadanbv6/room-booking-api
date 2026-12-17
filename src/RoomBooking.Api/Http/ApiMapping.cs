using RoomBooking.Api.Contracts;
using RoomBooking.Application.Bookings;
using RoomBooking.Application.Common;
using RoomBooking.Application.Rooms;

namespace RoomBooking.Api.Http;

/// <summary>
/// The seam between the use cases and HTTP. Two jobs: turn application results
/// into contracts, and turn a <see cref="Result{T}"/> into a status code.
/// </summary>
/// <remarks>
/// The records in <c>RoomBooking.Api.Contracts</c> are the wire format: the thing
/// a client is allowed to depend on. They are deliberately separate from the
/// application layer's DTOs, so a use case can change shape without breaking
/// clients, and a field can be renamed on the wire without touching a use case.
/// </remarks>
internal static class ApiMapping
{
    internal static RoomResponse ToResponse(this RoomDto room)
    {
        ArgumentNullException.ThrowIfNull(room);
        return new RoomResponse(room.Id, room.Name, room.Capacity);
    }

    internal static BookingResponse ToResponse(this BookingDto booking)
    {
        ArgumentNullException.ThrowIfNull(booking);

        return new BookingResponse(
            booking.Id,
            booking.RoomId,
            booking.RoomName,
            booking.Title,
            booking.Organizer,
            ToUtcOffset(booking.StartsAt),
            ToUtcOffset(booking.EndsAt));
    }

    /// <summary>
    /// A use case returns the value, a validation failure, "not found", or a
    /// conflict. This is the one place that decides which HTTP status each means.
    /// </summary>
    internal static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult> onSuccess, string conflictTitle)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);

        return result.Status switch
        {
            ResultStatus.Success => onSuccess(result.Value!),
            ResultStatus.Invalid => Results.ValidationProblem(ToValidationDictionary(result.ValidationErrors)),
            ResultStatus.NotFound => Results.NotFound(),
            ResultStatus.Conflict => Results.Problem(
                title: conflictTitle,
                detail: result.ConflictDetail,
                statusCode: StatusCodes.Status409Conflict),
            _ => throw new InvalidOperationException($"Unhandled result status '{result.Status}'."),
        };
    }

    private static Dictionary<string, string[]> ToValidationDictionary(IReadOnlyList<ValidationError> errors)
    {
        var byField = new Dictionary<string, string[]>(StringComparer.Ordinal);

        foreach (var group in errors.GroupBy(error => error.Field, StringComparer.Ordinal))
        {
            byField[group.Key] = group.Select(error => error.Message).ToArray();
        }

        return byField;
    }

    // The database hands back DateTime values marked as UTC; the wire format is
    // DateTimeOffset so every timestamp a client sees carries its offset.
    private static DateTimeOffset ToUtcOffset(DateTime utc) =>
        new(DateTime.SpecifyKind(utc, DateTimeKind.Utc));
}
