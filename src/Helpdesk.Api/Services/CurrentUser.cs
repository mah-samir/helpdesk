using System.Security.Claims;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Infrastructure.Identity;

namespace Helpdesk.Api.Services;

/// <summary>Reads the signed-in user from the access token's claims. Everything is null outside a request.</summary>
internal sealed class CurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    private ClaimsPrincipal? Principal => http.HttpContext?.User;

    public Guid? UserId => ParseGuid(HelpdeskClaims.UserId);

    public Guid? TenantId => ParseGuid(HelpdeskClaims.TenantId);

    public string? Role => Principal?.FindFirstValue(HelpdeskClaims.Role);

    private Guid? ParseGuid(string claim) =>
        Guid.TryParse(Principal?.FindFirstValue(claim), out var value) ? value : null;
}
