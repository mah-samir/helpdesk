using Helpdesk.Domain.Common;

namespace Helpdesk.Domain.Auth;

/// <summary>
/// A long-lived token that can be swapped for a new access token. Only a SHA-256 hash is stored,
/// tokens rotate on every use, and tokens that share a <see cref="FamilyId"/> come from one login.
/// If a token that was already used shows up again, the whole family is revoked (it was probably stolen).
/// </summary>
public sealed class RefreshToken : Entity
{
    private RefreshToken() { } // EF Core

    public Guid UserId { get; private set; }

    public Guid FamilyId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    /// <summary>Hash of the token that replaced this one when it was used.</summary>
    public string? ReplacedByHash { get; private set; }

    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && !IsExpired(now);

    public static RefreshToken Issue(Guid userId, Guid familyId, string tokenHash, DateTimeOffset now, TimeSpan lifetime) => new()
    {
        UserId = userId,
        FamilyId = familyId,
        TokenHash = tokenHash,
        CreatedAt = now,
        ExpiresAt = now + lifetime,
    };

    public void Revoke(DateTimeOffset now, string? replacedByHash = null)
    {
        if (RevokedAt is not null)
        {
            return;
        }

        RevokedAt = now;
        ReplacedByHash = replacedByHash;
    }
}
