using Helpdesk.Domain.Common;

namespace Helpdesk.Domain.Auth;

/// <summary>An admin's invite for someone to join the company as an agent. The link holds a one-time token.</summary>
public sealed class Invitation : Entity, ITenantOwned
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private Invitation() { } // EF Core

    public Guid TenantId { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public string TokenHash { get; private set; } = string.Empty;

    public Guid InvitedById { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? AcceptedAt { get; private set; }

    public static Invitation Create(Guid tenantId, string email, string tokenHash, Guid invitedById, DateTimeOffset now) => new()
    {
        TenantId = tenantId,
        Email = email.Trim().ToLowerInvariant(),
        TokenHash = tokenHash,
        InvitedById = invitedById,
        CreatedAt = now,
        ExpiresAt = now + Lifetime,
    };

    public bool CanBeAccepted(DateTimeOffset now) => AcceptedAt is null && now < ExpiresAt;

    public void Accept(DateTimeOffset now)
    {
        if (!CanBeAccepted(now))
        {
            throw new DomainException("invitation.invalid", "This invitation has expired or was already used.");
        }

        AcceptedAt = now;
    }
}
