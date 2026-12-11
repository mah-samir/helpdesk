namespace Helpdesk.Application.Features.Auth;

public sealed record CurrentUserDto(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    Guid TenantId,
    string TenantName,
    string TenantSlug);

/// <summary>
/// Result of any sign-in. The API puts <see cref="RefreshToken"/> in an HttpOnly cookie and
/// leaves it out of the response body, so browser scripts never see it.
/// </summary>
public sealed record AuthResult(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    CurrentUserDto User);
