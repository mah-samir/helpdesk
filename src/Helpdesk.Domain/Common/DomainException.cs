namespace Helpdesk.Domain.Common;

/// <summary>
/// Thrown when an operation would break a business rule, such as an invalid status change.
/// <see cref="Code"/> is a stable key the API uses to look up a localized message.
/// </summary>
public sealed class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
