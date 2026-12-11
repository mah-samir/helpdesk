using FluentValidation;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Abstractions.Services;
using Helpdesk.Application.Behaviors;
using Helpdesk.Application.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Tickets.Commands;

/// <summary>Assigns the ticket to an agent, or unassigns it when <see cref="AssigneeId"/> is null.</summary>
public sealed record AssignTicketCommand(Guid TicketId, Guid? AssigneeId) : IRequest<TicketSummaryDto>, IInvalidatesDashboard;

internal sealed class AssignTicketValidator : AbstractValidator<AssignTicketCommand>
{
    public AssignTicketValidator() => RuleFor(x => x.TicketId).NotEmpty();
}

internal sealed class AssignTicketHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    ITicketAuthorizer authorizer,
    IIdentityService identity,
    TicketReader reader,
    IRealtimeNotifier realtime,
    TimeProvider clock) : IRequestHandler<AssignTicketCommand, TicketSummaryDto>
{
    public async Task<TicketSummaryDto> Handle(AssignTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = await db.Tickets.SingleOrDefaultAsync(t => t.Id == request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Ticket", request.TicketId);

        await authorizer.EnsureAsync(ticket, TicketOperation.Manage);

        if (request.AssigneeId is { } assigneeId)
        {
            var assignee = await identity.FindByIdAsync(assigneeId, cancellationToken);
            if (assignee is null || assignee.TenantId != ticket.TenantId || !Roles.IsStaff(assignee.Role))
            {
                throw RequestValidationException.For("assigneeId", "Tickets can only be assigned to agents of this company.");
            }
        }

        var actorId = currentUser.RequireUserId();
        ticket.Assign(request.AssigneeId, actorId, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);

        var summary = await reader.ToSummaryAsync(ticket.Id, ticket.TenantId, cancellationToken);
        await realtime.TicketChangedAsync(ticket.TenantId, summary, cancellationToken);

        if (request.AssigneeId is { } newAssignee && newAssignee != actorId)
        {
            await realtime.NotifyUserAsync(newAssignee, new UserNotification("assigned", ticket.Id, ticket.Number, ticket.Subject), cancellationToken);
        }

        return summary;
    }
}
