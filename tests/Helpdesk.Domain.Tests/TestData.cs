using Helpdesk.Domain.Sla;
using Helpdesk.Domain.Tickets;

namespace Helpdesk.Domain.Tests;

internal static class TestData
{
    public static readonly Guid TenantId = Guid.NewGuid();
    public static readonly Guid CustomerId = Guid.NewGuid();
    public static readonly Guid AgentId = Guid.NewGuid();
    public static readonly DateTimeOffset Start = new(2026, 1, 5, 9, 0, 0, TimeSpan.Zero);

    /// <summary>High priority: first response within 60 minutes, resolution within 8 hours.</summary>
    public static SlaPolicy Policy(TicketPriority priority = TicketPriority.High) =>
        SlaPolicy.DefaultsFor(TenantId).Single(p => p.Priority == priority);

    public static Ticket NewTicket(TicketPriority priority = TicketPriority.High, params string[] tags) =>
        Ticket.Create(TenantId, 1, CustomerId, "  Printer down ", "It does not print", priority, null, tags, Policy(priority), Start);
}
