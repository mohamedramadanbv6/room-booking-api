namespace RoomBooking.Application.Common;

/// <summary>How a use case ended.</summary>
public enum ResultStatus
{
    Success,
    Invalid,
    NotFound,
    Conflict,
}

/// <summary>One thing the caller got wrong, keyed by the JSON field name it belongs to.</summary>
public sealed record ValidationError(string Field, string Message);

/// <summary>
/// The outcome of a use case: a value, or the reason there is no value.
/// </summary>
/// <remarks>
/// A use case can fail for reasons that are not exceptions: a field is wrong, a
/// room does not exist, a slot is taken. Exceptions would make those cases look
/// like bugs in the logs and would tie the application layer to one way of
/// reporting them. The API layer turns a <see cref="Result{T}"/> into the HTTP
/// status it means, and nothing below the API layer has to know about HTTP.
/// </remarks>
public sealed class Result<T>
    where T : class
{
    internal Result(ResultStatus status, T? value, IReadOnlyList<ValidationError> validationErrors, string? conflictDetail)
    {
        Status = status;
        Value = value;
        ValidationErrors = validationErrors;
        ConflictDetail = conflictDetail;
    }

    public ResultStatus Status { get; }

    /// <summary>The value, set only when <see cref="Status"/> is <see cref="ResultStatus.Success"/>.</summary>
    public T? Value { get; }

    public IReadOnlyList<ValidationError> ValidationErrors { get; }

    /// <summary>
    /// The sentence explaining a conflict, in the words the caller will show.
    /// It is produced here because only the use case knows which existing booking
    /// is in the way; the API layer only decides which status code carries it.
    /// </summary>
    public string? ConflictDetail { get; }
}

/// <summary>Factories for <see cref="Result{T}"/>, so callers never build an impossible state.</summary>
public static class Result
{
    public static Result<T> Success<T>(T value)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(ResultStatus.Success, value, [], null);
    }

    public static Result<T> Invalid<T>(IReadOnlyList<ValidationError> errors)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(errors);
        return new Result<T>(ResultStatus.Invalid, null, errors, null);
    }

    public static Result<T> Invalid<T>(string field, string message)
        where T : class =>
        Invalid<T>([new ValidationError(field, message)]);

    public static Result<T> NotFound<T>()
        where T : class =>
        new(ResultStatus.NotFound, null, [], null);

    public static Result<T> Conflict<T>(string detail)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(detail);
        return new Result<T>(ResultStatus.Conflict, null, [], detail);
    }
}
