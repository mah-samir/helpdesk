using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Events;
using Helpdesk.Domain.Tickets;
using Helpdesk.Domain.Tickets.Events;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Tickets.EventHandlers;

/// <summary>
/// Writes the ticket timeline. Runs inside the same save as the change, so a ticket can never
/// change without a matching history row.
/// </summary>
internal sealed class TicketHistoryRecorder(IApplicationDbContext db) :
    IDomainEventHandler<TicketCreated>,
    IDomainEventHandler<TicketStatusChanged>,
    IDomainEventHandler<TicketAssigned>,
    IDomainEventHandler<TicketPriorityChanged>,
    IDomainEventHandler<TicketMessageAdded>,
    IDomainEventHandler<TicketSlaStateChanged>
{
    public Task Handle(TicketCreated e, CancellationToken cancellationToken) =>
        Record(e, TicketEventType.Created, toValue: e.Number.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public Task Handle(TicketStatusChanged e, CancellationToken cancellationToken) =>
        Record(e, TicketEventType.StatusChanged, e.From.ToString(), e.To.ToString());

    public Task Handle(TicketAssigned e, CancellationToken cancellationToken) =>
        Record(e, TicketEventType.Assigned, e.From?.ToString(), e.To?.ToString());

    public Task Handle(TicketPriorityChanged e, CancellationToken cancellationToken) =>
        Record(e, TicketEventType.PriorityChanged, e.From.ToString(), e.To.ToString());

    public Task Handle(TicketMessageAdded e, CancellationToken cancellationToken) =>
        Record(e, e.IsInternal ? TicketEventType.NoteAdded : TicketEventType.Replied);

    public Task Handle(TicketSlaStateChanged e, CancellationToken cancellationToken) =>
        Record(e, TicketEventType.SlaStateChanged, e.From.ToString(), e.To.ToString());

    private async Task Record(TicketDomainEvent e, TicketEventType type, string? fromValue = null, string? toValue = null)
    {
        // Rows added earlier in this same save aren't in the database yet, so look at both.
        // The SLA job works across companies, so this looks past the tenant filter; the ticket id is enough.
        var saved = await db.TicketEvents
            .IgnoreQueryFilters()
            .Where(x => x.TicketId == e.TicketId)
            .MaxAsync(x => (int?)x.Sequence) ?? 0;
        var pending = db.TicketEvents.Local
            .Where(x => x.TicketId == e.TicketId)
            .Select(x => x.Sequence)
            .DefaultIfEmpty(0)
            .Max();

        var sequence = Math.Max(saved, pending) + 1;
        db.TicketEvents.Add(TicketEvent.Record(e.TenantId, e.TicketId, sequence, e.ActorId, type, e.OccurredAt, fromValue, toValue));
    }
}
