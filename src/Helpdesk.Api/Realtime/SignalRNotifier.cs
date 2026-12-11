using Helpdesk.Application.Abstractions.Services;
using Helpdesk.Application.Features.Tickets;
using Microsoft.AspNetCore.SignalR;

namespace Helpdesk.Api.Realtime;

internal sealed class SignalRNotifier(IHubContext<HelpdeskHub, IHelpdeskClient> hub) : IRealtimeNotifier
{
    public Task TicketChangedAsync(Guid tenantId, TicketSummaryDto ticket, CancellationToken cancellationToken) =>
        hub.Clients
            .Groups(HubGroups.Staff(tenantId), HubGroups.Ticket(ticket.Id), HubGroups.User(ticket.RequesterId))
            .TicketChanged(ticket);

    public Task MessageAddedAsync(Guid tenantId, Guid ticketId, TicketMessageDto message, CancellationToken cancellationToken) =>
        hub.Clients
            .Group(message.IsInternal ? HubGroups.TicketStaff(ticketId) : HubGroups.Ticket(ticketId))
            .MessageAdded(ticketId, message);

    public Task NotifyUserAsync(Guid userId, UserNotification notification, CancellationToken cancellationToken) =>
        hub.Clients.Group(HubGroups.User(userId)).Notification(notification);
}
