using Helpdesk.Domain.Common;

namespace Helpdesk.Domain.Tickets.Events;

/// <summary>Common shape for everything that happens to a ticket.</summary>
public abstract record TicketDomainEvent(Guid TenantId, Guid TicketId, Guid? ActorId, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record TicketCreated(Guid TenantId, Guid TicketId, Guid? ActorId, int Number, DateTimeOffset OccurredAt)
    : TicketDomainEvent(TenantId, TicketId, ActorId, OccurredAt);

public sealed record TicketStatusChanged(Guid TenantId, Guid TicketId, Guid? ActorId, TicketStatus From, TicketStatus To, DateTimeOffset OccurredAt)
    : TicketDomainEvent(TenantId, TicketId, ActorId, OccurredAt);

public sealed record TicketAssigned(Guid TenantId, Guid TicketId, Guid? ActorId, Guid? From, Guid? To, DateTimeOffset OccurredAt)
    : TicketDomainEvent(TenantId, TicketId, ActorId, OccurredAt);

public sealed record TicketPriorityChanged(Guid TenantId, Guid TicketId, Guid? ActorId, TicketPriority From, TicketPriority To, DateTimeOffset OccurredAt)
    : TicketDomainEvent(TenantId, TicketId, ActorId, OccurredAt);

public sealed record TicketMessageAdded(Guid TenantId, Guid TicketId, Guid? ActorId, Guid MessageId, bool IsInternal, DateTimeOffset OccurredAt)
    : TicketDomainEvent(TenantId, TicketId, ActorId, OccurredAt);

public sealed record TicketSlaStateChanged(Guid TenantId, Guid TicketId, int Number, Guid? AssigneeId, SlaState From, SlaState To, DateTimeOffset OccurredAt)
    : TicketDomainEvent(TenantId, TicketId, null, OccurredAt);
