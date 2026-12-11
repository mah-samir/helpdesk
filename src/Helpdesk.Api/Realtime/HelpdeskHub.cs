using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Services;
using Helpdesk.Application.Features.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Api.Realtime;

/// <summary>Methods the server calls on connected browsers.</summary>
public interface IHelpdeskClient
{
    Task TicketChanged(TicketSummaryDto ticket);

    Task MessageAdded(Guid ticketId, TicketMessageDto message);

    Task Notification(UserNotification notification);
}

/// <summary>Group names, kept in one place so the hub and the notifier always agree.</summary>
public static class HubGroups
{
    public static string Staff(Guid tenantId) => $"tenant:{tenantId}:staff";

    public static string User(Guid userId) => $"user:{userId}";

    public static string Ticket(Guid ticketId) => $"ticket:{ticketId}";

    public static string TicketStaff(Guid ticketId) => $"ticket:{ticketId}:staff";
}

/// <summary>
/// One hub for the app. On connect, staff join their company's queue group and everyone joins a
/// personal group. Ticket pages call <see cref="JoinTicket"/>, which checks access first.
/// </summary>
[Authorize]
public sealed class HelpdeskHub(ICurrentUser currentUser, IApplicationDbContext db, ITicketAuthorizer authorizer) : Hub<IHelpdeskClient>
{
    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.User(currentUser.RequireUserId()));

        if (currentUser.IsStaff)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Staff(currentUser.RequireTenantId()));
        }

        await base.OnConnectedAsync();
    }

    public async Task JoinTicket(Guid ticketId)
    {
        var ticket = await db.Tickets.AsNoTracking().SingleOrDefaultAsync(t => t.Id == ticketId)
            ?? throw new HubException("Ticket not found.");

        await authorizer.EnsureAsync(ticket, TicketOperation.View);
        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Ticket(ticketId));

        if (currentUser.IsStaff)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.TicketStaff(ticketId));
        }
    }

    public async Task LeaveTicket(Guid ticketId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubGroups.Ticket(ticketId));
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubGroups.TicketStaff(ticketId));
    }
}
