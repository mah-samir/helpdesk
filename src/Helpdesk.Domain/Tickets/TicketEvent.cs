using Helpdesk.Domain.Common;

namespace Helpdesk.Domain.Tickets;

/// <summary>
/// One line in a ticket's history timeline. Rows are written from domain events,
/// so the timeline can never drift from what actually happened to the ticket.
/// </summary>
public sealed class TicketEvent : Entity, ITenantOwned
{
    private TicketEvent() { } // EF Core

    public Guid TenantId { get; private set; }

    public Guid TicketId { get; private set; }

    /// <summary>The user who made the change, or null when the system did (for example the SLA job).</summary>
    public Guid? ActorId { get; private set; }

    public TicketEventType Type { get; private set; }

    public string? FromValue { get; private set; }

    public string? ToValue { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>
    /// Position in the ticket's timeline. One action can cause several events at the same instant
    /// (a first reply also opens the ticket), so time alone can't order them.
    /// </summary>
    public int Sequence { get; private set; }

    public static TicketEvent Record(
        Guid tenantId,
        Guid ticketId,
        int sequence,
        Guid? actorId,
        TicketEventType type,
        DateTimeOffset occurredAt,
        string? fromValue = null,
        string? toValue = null) => new()
    {
        TenantId = tenantId,
        TicketId = ticketId,
        Sequence = sequence,
        ActorId = actorId,
        Type = type,
        FromValue = fromValue,
        ToValue = toValue,
        OccurredAt = occurredAt,
    };
}
