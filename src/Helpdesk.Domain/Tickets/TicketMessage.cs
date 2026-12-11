using Helpdesk.Domain.Common;

namespace Helpdesk.Domain.Tickets;

/// <summary>A reply on a ticket. Internal notes are only visible to agents.</summary>
public sealed class TicketMessage : Entity, ITenantOwned
{
    private TicketMessage() { } // EF Core

    internal TicketMessage(Guid tenantId, Guid ticketId, Guid authorId, string body, bool isInternal, DateTimeOffset createdAt)
    {
        TenantId = tenantId;
        TicketId = ticketId;
        AuthorId = authorId;
        Body = body;
        IsInternal = isInternal;
        CreatedAt = createdAt;
    }

    public Guid TenantId { get; private set; }

    public Guid TicketId { get; private set; }

    public Guid AuthorId { get; private set; }

    public string Body { get; private set; } = string.Empty;

    public bool IsInternal { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
