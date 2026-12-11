using Helpdesk.Domain.Tickets;

namespace Helpdesk.Application.Abstractions.Auth;

public enum TicketOperation
{
    /// <summary>Read the ticket and its public replies.</summary>
    View,

    /// <summary>Add a public reply.</summary>
    Reply,

    /// <summary>Internal notes, status, priority and assignment.</summary>
    Manage,
}

/// <summary>
/// Resource-based authorization for a single ticket. The query filter already hides other companies'
/// tickets; this is the second check that also covers who inside the company may do what.
/// </summary>
public interface ITicketAuthorizer
{
    /// <summary>Throws NotFound when the user may not even see the ticket, Forbidden otherwise.</summary>
    Task EnsureAsync(Ticket ticket, TicketOperation operation);
}
