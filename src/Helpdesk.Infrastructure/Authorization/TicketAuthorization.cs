using System.Security.Claims;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Exceptions;
using Helpdesk.Domain.Tickets;
using Helpdesk.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace Helpdesk.Infrastructure.Authorization;

public sealed record TicketRequirement(TicketOperation Operation) : IAuthorizationRequirement;

/// <summary>
/// Resource-based rules for one ticket. Staff may do anything with their own company's tickets.
/// Customers may view and reply to tickets they opened, and nothing else.
/// </summary>
public sealed class TicketAuthorizationHandler : AuthorizationHandler<TicketRequirement, Ticket>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, TicketRequirement requirement, Ticket ticket)
    {
        var user = context.User;
        if (!Guid.TryParse(user.FindFirstValue(HelpdeskClaims.TenantId), out var tenantId) || tenantId != ticket.TenantId)
        {
            return Task.CompletedTask;
        }

        var role = user.FindFirstValue(HelpdeskClaims.Role);
        var isRequester = Guid.TryParse(user.FindFirstValue(HelpdeskClaims.UserId), out var userId) && userId == ticket.RequesterId;

        var allowed = requirement.Operation switch
        {
            _ when Roles.IsStaff(role) => true,
            TicketOperation.View or TicketOperation.Reply => isRequester,
            _ => false,
        };

        if (allowed)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Runs the handler above through ASP.NET Core's <see cref="IAuthorizationService"/>.</summary>
internal sealed class TicketAuthorizer(IAuthorizationService authorization, IHttpContextAccessor http) : ITicketAuthorizer
{
    public async Task EnsureAsync(Ticket ticket, TicketOperation operation)
    {
        var user = http.HttpContext?.User ?? new ClaimsPrincipal();

        // If they can't even see it, answer as if it doesn't exist so ticket ids can't be probed.
        if (!(await authorization.AuthorizeAsync(user, ticket, new TicketRequirement(TicketOperation.View))).Succeeded)
        {
            throw new NotFoundException("Ticket", ticket.Id);
        }

        if (operation != TicketOperation.View && !(await authorization.AuthorizeAsync(user, ticket, new TicketRequirement(operation))).Succeeded)
        {
            throw new ForbiddenException();
        }
    }
}
