using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Domain.Tickets;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Tickets;

/// <summary>
/// Turns tickets into DTOs. People's names live in the Identity tables, so they are fetched in one
/// extra query per page instead of joining across the boundary.
/// </summary>
internal sealed class TicketReader(IApplicationDbContext db, IIdentityService identity)
{
    private sealed record Row(
        Guid Id, int Number, string Subject, TicketStatus Status, TicketPriority Priority, SlaState SlaState,
        Guid? CategoryId, string? CategoryName, IReadOnlyList<string> Tags, Guid RequesterId, Guid? AssigneeId,
        DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, DateTimeOffset? FirstRespondedAt,
        DateTimeOffset FirstResponseDueAt, DateTimeOffset ResolutionDueAt);

    public async Task<List<TicketSummaryDto>> ToSummariesAsync(
        IQueryable<Ticket> query, Guid tenantId, CancellationToken cancellationToken, bool ignoreTenantFilter = false)
    {
        var categories = ignoreTenantFilter ? db.Categories.IgnoreQueryFilters() : db.Categories;
        var rows = await query
            .Select(t => new Row(
                t.Id, t.Number, t.Subject, t.Status, t.Priority, t.SlaState,
                t.CategoryId,
                categories.Where(c => c.Id == t.CategoryId).Select(c => c.Name).FirstOrDefault(),
                t.Tags, t.RequesterId, t.AssigneeId, t.CreatedAt, t.UpdatedAt, t.FirstRespondedAt,
                t.FirstResponseDueAt, t.ResolutionDueAt))
            .ToListAsync(cancellationToken);

        var userIds = rows.Select(r => r.RequesterId)
            .Concat(rows.Where(r => r.AssigneeId.HasValue).Select(r => r.AssigneeId!.Value));
        var names = await identity.GetNamesAsync(tenantId, userIds, cancellationToken);

        return rows.Select(r => new TicketSummaryDto(
            r.Id, r.Number, r.Subject, r.Status, r.Priority, r.SlaState, r.CategoryId, r.CategoryName, r.Tags,
            r.RequesterId, names.GetValueOrDefault(r.RequesterId, "?"),
            r.AssigneeId, r.AssigneeId is { } a ? names.GetValueOrDefault(a) : null,
            r.CreatedAt, r.UpdatedAt,
            DueAt(r.Status, r.FirstRespondedAt, r.FirstResponseDueAt, r.ResolutionDueAt))).ToList();
    }

    /// <param name="ignoreTenantFilter">Only for system work with no signed-in user, such as the SLA job.</param>
    public async Task<TicketSummaryDto> ToSummaryAsync(Guid ticketId, Guid tenantId, CancellationToken cancellationToken, bool ignoreTenantFilter = false)
    {
        var tickets = ignoreTenantFilter ? db.Tickets.IgnoreQueryFilters() : db.Tickets;
        var list = await ToSummariesAsync(tickets.AsNoTracking().Where(t => t.Id == ticketId), tenantId, cancellationToken, ignoreTenantFilter);
        return list.Single();
    }

    private static DateTimeOffset? DueAt(TicketStatus status, DateTimeOffset? firstRespondedAt, DateTimeOffset firstDue, DateTimeOffset resolutionDue) =>
        status is TicketStatus.Resolved or TicketStatus.Closed ? null : firstRespondedAt is null ? firstDue : resolutionDue;
}
