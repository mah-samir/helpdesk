using Helpdesk.Domain.Common;
using Helpdesk.Domain.Tickets;

namespace Helpdesk.Domain.Sla;

/// <summary>
/// How fast a company promises to answer and to resolve tickets of one priority.
/// Each company has one policy per priority.
/// </summary>
public sealed class SlaPolicy : Entity, ITenantOwned
{
    private SlaPolicy() { } // EF Core

    public Guid TenantId { get; private set; }

    public TicketPriority Priority { get; private set; }

    public int FirstResponseMinutes { get; private set; }

    public int ResolutionMinutes { get; private set; }

    public TimeSpan FirstResponseTarget => TimeSpan.FromMinutes(FirstResponseMinutes);

    public TimeSpan ResolutionTarget => TimeSpan.FromMinutes(ResolutionMinutes);

    public static SlaPolicy Create(Guid tenantId, TicketPriority priority, int firstResponseMinutes, int resolutionMinutes)
    {
        var policy = new SlaPolicy { TenantId = tenantId, Priority = priority };
        policy.Update(firstResponseMinutes, resolutionMinutes);
        return policy;
    }

    public void Update(int firstResponseMinutes, int resolutionMinutes)
    {
        if (firstResponseMinutes <= 0 || resolutionMinutes <= 0)
        {
            throw new DomainException("sla.targets_positive", "SLA targets must be greater than zero.");
        }

        if (resolutionMinutes < firstResponseMinutes)
        {
            throw new DomainException("sla.resolution_before_response", "Resolution target cannot be shorter than first response target.");
        }

        FirstResponseMinutes = firstResponseMinutes;
        ResolutionMinutes = resolutionMinutes;
    }

    /// <summary>Sensible starting targets for a new company. Admins can change them later.</summary>
    public static IReadOnlyList<SlaPolicy> DefaultsFor(Guid tenantId) =>
    [
        Create(tenantId, TicketPriority.Urgent, firstResponseMinutes: 30, resolutionMinutes: 4 * 60),
        Create(tenantId, TicketPriority.High, firstResponseMinutes: 60, resolutionMinutes: 8 * 60),
        Create(tenantId, TicketPriority.Normal, firstResponseMinutes: 4 * 60, resolutionMinutes: 24 * 60),
        Create(tenantId, TicketPriority.Low, firstResponseMinutes: 8 * 60, resolutionMinutes: 72 * 60),
    ];
}
