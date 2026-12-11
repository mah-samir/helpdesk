using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Domain.Tickets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace Helpdesk.Application.Features.Dashboard;

public sealed record StatusCount(TicketStatus Status, int Count);

public sealed record AgentLoad(Guid AgentId, string Name, int OpenTickets);

/// <param name="BreachRate">Share of tickets opened in the last 30 days that missed a target, from 0 to 1.</param>
/// <param name="AverageFirstResponseMinutes">For tickets opened in the last 30 days that got a reply; null when none did.</param>
public sealed record DashboardDto(
    IReadOnlyList<StatusCount> ByStatus,
    int OpenTickets,
    int AtRisk,
    int Breached,
    double BreachRate,
    double? AverageFirstResponseMinutes,
    IReadOnlyList<AgentLoad> TicketsPerAgent,
    DateTimeOffset GeneratedAt);

public static class DashboardCache
{
    public static string KeyFor(Guid tenantId) => $"dashboard:{tenantId}";

    public static string TagFor(Guid tenantId) => $"tenant:{tenantId}:dashboard";
}

/// <summary>
/// Headline numbers for the company. Cached for a minute and dropped whenever a ticket changes,
/// so the page is cheap to refresh but never shows stale numbers after a change.
/// </summary>
public sealed record GetDashboardQuery : IRequest<DashboardDto>;

internal sealed class GetDashboardHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IIdentityService identity,
    HybridCache cache,
    TimeProvider clock) : IRequestHandler<GetDashboardQuery, DashboardDto>
{
    private static readonly HybridCacheEntryOptions CacheOptions = new() { Expiration = TimeSpan.FromMinutes(1), LocalCacheExpiration = TimeSpan.FromMinutes(1) };

    private static readonly TicketStatus[] OpenStatuses = [TicketStatus.New, TicketStatus.Open, TicketStatus.Pending];

    public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
    {
        var tenantId = currentUser.RequireTenantId();

        return await cache.GetOrCreateAsync(
            DashboardCache.KeyFor(tenantId),
            (tenantId, self: this),
            static (state, ct) => new ValueTask<DashboardDto>(state.self.BuildAsync(state.tenantId, ct)),
            CacheOptions,
            tags: [DashboardCache.TagFor(tenantId)],
            cancellationToken: cancellationToken);
    }

    private async Task<DashboardDto> BuildAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var since = now.AddDays(-30);

        // The cache may run this factory outside the request's async context, where the signed-in
        // user (and so the tenant filter) isn't available. Filter by the captured tenant explicitly.
        var tickets = db.Tickets.IgnoreQueryFilters().Where(t => t.TenantId == tenantId);

        var byStatus = await tickets
            .GroupBy(t => t.Status)
            .Select(g => new StatusCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        var open = tickets.Where(t => OpenStatuses.Contains(t.Status));
        var atRisk = await open.CountAsync(t => t.SlaState == SlaState.AtRisk, cancellationToken);
        var breached = await open.CountAsync(t => t.SlaState == SlaState.Breached, cancellationToken);

        var recent = tickets.Where(t => t.CreatedAt >= since);
        var recentCount = await recent.CountAsync(cancellationToken);
        var recentBreached = await recent.CountAsync(t => t.SlaBreachedAt != null, cancellationToken);

        // Durations are worked out in memory: it keeps the query portable and the row count is bounded to 30 days.
        var responseTimes = await recent
            .Where(t => t.FirstRespondedAt != null)
            .Select(t => new { t.CreatedAt, t.FirstRespondedAt })
            .ToListAsync(cancellationToken);

        var perAgent = await open
            .Where(t => t.AssigneeId != null)
            .GroupBy(t => t.AssigneeId!.Value)
            .Select(g => new { AgentId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var staff = await identity.ListStaffAsync(tenantId, cancellationToken);
        var loads = staff
            .Select(s => new AgentLoad(s.Id, s.FullName, perAgent.FirstOrDefault(p => p.AgentId == s.Id)?.Count ?? 0))
            .OrderByDescending(a => a.OpenTickets)
            .ThenBy(a => a.Name)
            .ToList();

        return new DashboardDto(
            Enum.GetValues<TicketStatus>().Select(s => new StatusCount(s, byStatus.FirstOrDefault(b => b.Status == s)?.Count ?? 0)).ToList(),
            byStatus.Where(b => OpenStatuses.Contains(b.Status)).Sum(b => b.Count),
            atRisk,
            breached,
            recentCount == 0 ? 0 : Math.Round(recentBreached / (double)recentCount, 3),
            responseTimes.Count == 0 ? null : Math.Round(responseTimes.Average(r => (r.FirstRespondedAt!.Value - r.CreatedAt).TotalMinutes), 1),
            loads,
            now);
    }
}
