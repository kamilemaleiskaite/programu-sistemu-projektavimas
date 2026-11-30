namespace TeamChat.Shared.Errors;

/// <summary>Error codes from the API contract (openapi.yaml, ErrorCode).</summary>
public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string NotFound = "NOT_FOUND";
    public const string InternalError = "INTERNAL_ERROR";
}

/// <summary>
/// A business rule violation. The API layer turns it into the flat
/// <c>{"error", "message", "details"}</c> response (USE-03).
/// </summary>
public class AppException(
    string code,
    string message,
    IReadOnlyDictionary<string, string>? details = null) : Exception(message)
{
    public string Code { get; } = code;
    public IReadOnlyDictionary<string, string>? Details { get; } = details;
}

public sealed class ValidationException(string field, string reason)
    : AppException(ErrorCodes.ValidationFailed, "Some fields are invalid.",
        new Dictionary<string, string> { [field] = reason });

public sealed class NotFoundException(string message)
    : AppException(ErrorCodes.NotFound, message);
