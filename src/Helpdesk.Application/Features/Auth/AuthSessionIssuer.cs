using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Domain.Auth;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Auth;

/// <summary>Creates the access token and refresh token pair that every sign-in flow ends with.</summary>
internal sealed class AuthSessionIssuer(IApplicationDbContext db, ITokenService tokens, TimeProvider clock)
{
    /// <param name="familyId">Pass the existing family when rotating; leave null for a fresh login.</param>
    public async Task<AuthResult> IssueAsync(UserAccount user, Guid? familyId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var tenant = await db.Tenants.AsNoTracking().SingleAsync(t => t.Id == user.TenantId, cancellationToken);

        var access = tokens.CreateAccessToken(user);
        var refresh = tokens.GenerateOpaqueToken();
        var stored = RefreshToken.Issue(user.Id, familyId ?? Guid.CreateVersion7(), tokens.Hash(refresh), now, tokens.RefreshTokenLifetime);

        db.RefreshTokens.Add(stored);
        await db.SaveChangesAsync(cancellationToken);

        return new AuthResult(
            access.Token,
            access.ExpiresAt,
            refresh,
            stored.ExpiresAt,
            new CurrentUserDto(user.Id, user.Email, user.FullName, user.Role, tenant.Id, tenant.Name, tenant.Slug));
    }
}
