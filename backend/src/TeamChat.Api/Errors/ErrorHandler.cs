using Microsoft.AspNetCore.Diagnostics;
using TeamChat.Shared.Errors;

namespace TeamChat.Api.Errors;

/// <summary>
/// Turns every failure into the flat error body of the contract:
/// <c>{"error": "&lt;CODE&gt;", "message": "&lt;text&gt;", "details": {...}}</c> (USE-03).
/// </summary>
public sealed class ErrorHandler(ILogger<ErrorHandler> logger) : IExceptionHandler
{
    public sealed record ErrorResponse(string Error, string Message, IReadOnlyDictionary<string, string>? Details = null);

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, body) = exception switch
        {
            AppException app => (StatusFor(app.Code), new ErrorResponse(app.Code, app.Message, app.Details)),
            BadHttpRequestException => (StatusCodes.Status400BadRequest,
                new ErrorResponse(ErrorCodes.ValidationFailed, "The request body is not valid JSON for this endpoint.")),
            _ => (StatusCodes.Status500InternalServerError,
                new ErrorResponse(ErrorCodes.InternalError, "Something went wrong. Please try again."))
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled error on {Path}", context.Request.Path);

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(body, cancellationToken);
        return true;
    }

    /// <summary>Response for a controller request whose body or parameters could not be bound.</summary>
    public static Microsoft.AspNetCore.Mvc.IActionResult InvalidRequest(Microsoft.AspNetCore.Mvc.ActionContext context)
    {
        // Keys are JSON paths such as "$.client_message_id"; "request" is only the C# parameter name.
        var details = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Select(entry => entry.Key.TrimStart('$', '.'))
            .Where(key => key.Length > 0 && key != "request")
            .Distinct()
            .ToDictionary(key => key, _ => "This value is missing or has the wrong format.");
        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(
            new ErrorResponse(ErrorCodes.ValidationFailed, "Some fields are invalid.", details.Count > 0 ? details : null));
    }

    /// <summary>
    /// Fills in error responses that ASP.NET produces without a body (unknown URL, missing or
    /// non-JSON body, wrong HTTP method), so clients always get the same error format.
    /// </summary>
    public static Task WriteEmptyErrorAsync(Microsoft.AspNetCore.Diagnostics.StatusCodeContext context)
    {
        var response = context.HttpContext.Response;
        var body = response.StatusCode switch
        {
            StatusCodes.Status404NotFound => new ErrorResponse(ErrorCodes.NotFound, "Endpoint not found."),
            StatusCodes.Status405MethodNotAllowed => new ErrorResponse(ErrorCodes.NotFound, "This endpoint does not support that HTTP method."),
            StatusCodes.Status415UnsupportedMediaType => new ErrorResponse(ErrorCodes.ValidationFailed, "Send the request body as JSON (Content-Type: application/json)."),
            < 500 => new ErrorResponse(ErrorCodes.ValidationFailed, "The request is not valid."),
            _ => new ErrorResponse(ErrorCodes.InternalError, "Something went wrong. Please try again.")
        };
        return response.WriteAsJsonAsync(body);
    }

    private static int StatusFor(string code) => code switch
    {
        ErrorCodes.ValidationFailed => StatusCodes.Status400BadRequest,
        ErrorCodes.NotFound => StatusCodes.Status404NotFound,
        _ => StatusCodes.Status500InternalServerError
    };
}
