using System.Net;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Abstractions.Services;
using Helpdesk.Application.Features.Dashboard;
using Helpdesk.Application.Features.Tickets;
using Helpdesk.Domain.Tickets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace Helpdesk.Application.Features.Sla;

/// <summary>
/// Checks every open ticket against its deadline and flags the ones that are at risk or breached.
/// Run by a background job every minute, across all companies, so it bypasses the tenant filter on purpose.
/// Returns how many tickets changed state.
/// </summary>
public sealed record EvaluateSlaCommand : IRequest<int>;

internal sealed class EvaluateSlaHandler(
    IApplicationDbContext db,
    IIdentityService identity,
    TicketReader reader,
    IRealtimeNotifier realtime,
    IEmailSender email,
    IAppLinks links,
    HybridCache cache,
    TimeProvider clock,
    ILogger<EvaluateSlaHandler> logger) : IRequestHandler<EvaluateSlaCommand, int>
{
    private const int BatchSize = 500;

    public async Task<int> Handle(EvaluateSlaCommand request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();

        // Only tickets whose clock is running and that aren't already breached can change state.
        var candidates = await db.Tickets
            .IgnoreQueryFilters()
            .Where(t => t.Status != TicketStatus.Resolved && t.Status != TicketStatus.Closed && t.SlaState != SlaState.Breached)
            .OrderBy(t => t.CreatedAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        var changed = candidates.Where(t => t.EvaluateSla(now)).ToList();
        if (changed.Count == 0)
        {
            return 0;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("SLA check flagged {Count} ticket(s)", changed.Count);

        foreach (var ticket in changed)
        {
            await NotifyAsync(ticket, cancellationToken);
        }

        foreach (var tenantId in changed.Select(t => t.TenantId).Distinct())
        {
            await cache.RemoveByTagAsync(DashboardCache.TagFor(tenantId), cancellationToken);
        }

        return changed.Count;
    }

    private async Task NotifyAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        var summary = await reader.ToSummaryAsync(ticket.Id, ticket.TenantId, cancellationToken, ignoreTenantFilter: true);
        await realtime.TicketChangedAsync(ticket.TenantId, summary, cancellationToken);

        if (ticket.AssigneeId is not { } assigneeId)
        {
            return;
        }

        var type = ticket.SlaState == SlaState.Breached ? "sla_breached" : "sla_at_risk";
        await realtime.NotifyUserAsync(assigneeId, new UserNotification(type, ticket.Id, ticket.Number, ticket.Subject), cancellationToken);

        if (ticket.SlaState == SlaState.Breached && await identity.FindByIdAsync(assigneeId, cancellationToken) is { } agent)
        {
            await email.SendAsync(
                agent.Email,
                $"Ticket #{ticket.Number} missed its deadline",
                $"<p><strong>{WebUtility.HtmlEncode(ticket.Subject)}</strong> is past its SLA target.</p>" +
                $"<p><a href=\"{links.Ticket(ticket.Id)}\">Open the ticket</a></p>",
                cancellationToken);
        }
    }
}
