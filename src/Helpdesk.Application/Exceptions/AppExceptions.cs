namespace Helpdesk.Application.Exceptions;

/// <summary>
/// Exceptions the API turns into ProblemDetails responses. Each carries a stable <c>Code</c>
/// that the API uses to pick a message in the caller's language.
/// </summary>
public abstract class AppException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>404. Also used when a row exists but belongs to someone else, so nothing leaks.</summary>
public sealed class NotFoundException(string resource, object key)
    : AppException("not_found", $"{resource} '{key}' was not found.");

/// <summary>401: not signed in, or the credentials were wrong.</summary>
public sealed class UnauthorizedException(string code = "auth.unauthorized", string message = "Authentication is required.")
    : AppException(code, message);

/// <summary>403: signed in, but not allowed to do this.</summary>
public sealed class ForbiddenException(string code = "auth.forbidden", string message = "You are not allowed to do this.")
    : AppException(code, message);

/// <summary>409: the request clashes with the current state, such as an email already in use.</summary>
public sealed class ConflictException(string code, string message) : AppException(code, message);

/// <summary>400 with errors per field.</summary>
public sealed class RequestValidationException(IReadOnlyDictionary<string, string[]> errors)
    : AppException("validation", "One or more validation errors occurred.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;

    public static RequestValidationException For(string field, string error) => new(new Dictionary<string, string[]> { [field] = [error] });
}
