using Helpdesk.Application.Features.Tickets;

namespace Helpdesk.Application.Abstractions.Services;

/// <summary>A small pop-up message for one user, such as "Ticket #42 is at risk".</summary>
public sealed record UserNotification(string Type, Guid TicketId, int TicketNumber, string Subject);

/// <summary>Pushes changes to connected browsers. Implemented with SignalR.</summary>
public interface IRealtimeNotifier
{
    /// <summary>A ticket was created or changed: updates the company's queue and anyone viewing the ticket.</summary>
    Task TicketChangedAsync(Guid tenantId, TicketSummaryDto ticket, CancellationToken cancellationToken);

    /// <summary>A reply or note was added. Internal notes only go to agents.</summary>
    Task MessageAddedAsync(Guid tenantId, Guid ticketId, TicketMessageDto message, CancellationToken cancellationToken);

    Task NotifyUserAsync(Guid userId, UserNotification notification, CancellationToken cancellationToken);
}
