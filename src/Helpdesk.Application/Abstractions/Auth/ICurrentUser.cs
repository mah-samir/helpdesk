using Helpdesk.Application.Exceptions;

namespace Helpdesk.Application.Abstractions.Auth;

/// <summary>Who is making the current request, read from the access token.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }

    Guid? TenantId { get; }

    string? Role { get; }

    bool IsStaff => Roles.IsStaff(Role);

    Guid RequireUserId() => UserId ?? throw new UnauthorizedException();

    Guid RequireTenantId() => TenantId ?? throw new UnauthorizedException();
}
