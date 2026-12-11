using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Helpdesk.Application.Features.Auth;

/// <summary>Swaps a refresh token for a new access token and a new refresh token (rotation).</summary>
public sealed record RefreshSessionCommand(string RefreshToken) : IRequest<AuthResult>;

internal sealed class RefreshSessionHandler(
    IApplicationDbContext db,
    ITokenService tokens,
    IIdentityService identity,
    AuthSessionIssuer sessions,
    TimeProvider clock,
    ILogger<RefreshSessionHandler> logger) : IRequestHandler<RefreshSessionCommand, AuthResult>
{
    public async Task<AuthResult> Handle(RefreshSessionCommand request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var hash = tokens.Hash(request.RefreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken)
            ?? throw Invalid();

        if (stored.RevokedAt is not null)
        {
            // A token that was already swapped is being used again. Either the user's token was stolen
            // or the thief is the one who used it first; we can't tell, so end every session in the family.
            logger.LogWarning("Refresh token reuse detected for user {UserId}; revoking family {FamilyId}", stored.UserId, stored.FamilyId);
            await RevokeFamilyAsync(stored.FamilyId, now, cancellationToken);
            throw Invalid();
        }

        if (stored.IsExpired(now))
        {
            throw Invalid();
        }

        var user = await identity.FindByIdAsync(stored.UserId, cancellationToken) ?? throw Invalid();

        var result = await sessions.IssueAsync(user, stored.FamilyId, cancellationToken);
        stored.Revoke(now, replacedByHash: tokens.Hash(result.RefreshToken));
        await db.SaveChangesAsync(cancellationToken);

        return result;
    }

    private async Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var family = await db.RefreshTokens.Where(t => t.FamilyId == familyId && t.RevokedAt == null).ToListAsync(cancellationToken);
        family.ForEach(t => t.Revoke(now));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static UnauthorizedException Invalid() => new("auth.invalid_refresh_token", "Your session has expired. Please sign in again.");
}
