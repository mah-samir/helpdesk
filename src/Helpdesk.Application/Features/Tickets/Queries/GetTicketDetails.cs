using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Exceptions;
using Helpdesk.Domain.Tickets;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Tickets.Queries;

/// <summary>
/// One ticket with its conversation. Customers see only public replies and no history;
/// agents also see internal notes and the full timeline.
/// </summary>
public sealed record GetTicketDetailsQuery(Guid TicketId) : IRequest<TicketDetailsDto>;

internal sealed class GetTicketDetailsHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    ITicketAuthorizer authorizer,
    IIdentityService identity,
    TicketReader reader) : IRequestHandler<GetTicketDetailsQuery, TicketDetailsDto>
{
    public async Task<TicketDetailsDto> Handle(GetTicketDetailsQuery request, CancellationToken cancellationToken)
    {
        var ticket = await db.Tickets.AsNoTracking().SingleOrDefaultAsync(t => t.Id == request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Ticket", request.TicketId);

        await authorizer.EnsureAsync(ticket, TicketOperation.View);

        var tenantId = currentUser.RequireTenantId();
        var isStaff = currentUser.IsStaff;

        var messages = await db.TicketMessages
            .Where(m => m.TicketId == ticket.Id && (isStaff || !m.IsInternal))
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

        var history = isStaff
            ? await db.TicketEvents.Where(e => e.TicketId == ticket.Id).OrderBy(e => e.Sequence).ToListAsync(cancellationToken)
            : [];

        var assignedIds = history
            .Where(e => e.Type == TicketEventType.Assigned)
            .SelectMany(e => new[] { e.FromValue, e.ToValue })
            .Select(v => Guid.TryParse(v, out var id) ? id : (Guid?)null)
            .OfType<Guid>();

        var userIds = messages.Select(m => m.AuthorId)
            .Concat(history.Where(e => e.ActorId.HasValue).Select(e => e.ActorId!.Value))
            .Concat(assignedIds);
        var names = await identity.GetNamesAsync(tenantId, userIds, cancellationToken);
        var staffIds = (await identity.ListStaffAsync(tenantId, cancellationToken)).Select(s => s.Id).ToHashSet();

        var summary = await reader.ToSummaryAsync(ticket.Id, tenantId, cancellationToken);

        return new TicketDetailsDto(
            summary,
            ticket.Description,
            ticket.FirstResponseDueAt,
            ticket.ResolutionDueAt,
            ticket.FirstRespondedAt,
            ticket.ResolvedAt,
            ticket.ClosedAt,
            isStaff ? TicketStatusRules.NextStatuses(ticket.Status) : [],
            messages.Select(m => new TicketMessageDto(
                m.Id, m.AuthorId, names.GetValueOrDefault(m.AuthorId, "?"), staffIds.Contains(m.AuthorId), m.Body, m.IsInternal, m.CreatedAt)).ToList(),
            history.Select(e => new TicketEventDto(
                e.Id,
                e.Type,
                e.ActorId is { } actor ? names.GetValueOrDefault(actor) : null,
                NameOrValue(e, e.FromValue),
                NameOrValue(e, e.ToValue),
                e.OccurredAt)).ToList());

        string? NameOrValue(TicketEvent e, string? value) =>
            e.Type == TicketEventType.Assigned && Guid.TryParse(value, out var id) ? names.GetValueOrDefault(id, value) : value;
    }
}
