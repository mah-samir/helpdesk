using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Auth;

/// <summary>Ends the session that the refresh token belongs to. Unknown tokens are ignored.</summary>
public sealed record LogoutCommand(string? RefreshToken) : IRequest<Unit>;

internal sealed class LogoutHandler(IApplicationDbContext db, ITokenService tokens, TimeProvider clock)
    : IRequestHandler<LogoutCommand, Unit>
{
    public async Task<Unit> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.RefreshToken))
        {
            return Unit.Value;
        }

        var hash = tokens.Hash(request.RefreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (stored is null)
        {
            return Unit.Value;
        }

        var now = clock.GetUtcNow();
        var family = await db.RefreshTokens.Where(t => t.FamilyId == stored.FamilyId && t.RevokedAt == null).ToListAsync(cancellationToken);
        family.ForEach(t => t.Revoke(now));
        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
