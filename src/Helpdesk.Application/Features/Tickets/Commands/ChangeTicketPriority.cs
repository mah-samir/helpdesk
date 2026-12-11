using FluentValidation;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Abstractions.Services;
using Helpdesk.Application.Behaviors;
using Helpdesk.Application.Exceptions;
using Helpdesk.Domain.Tickets;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Tickets.Commands;

public sealed record ChangeTicketPriorityCommand(Guid TicketId, TicketPriority Priority) : IRequest<TicketSummaryDto>, IInvalidatesDashboard;

internal sealed class ChangeTicketPriorityValidator : AbstractValidator<ChangeTicketPriorityCommand>
{
    public ChangeTicketPriorityValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.Priority).IsInEnum();
    }
}

internal sealed class ChangeTicketPriorityHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    ITicketAuthorizer authorizer,
    TicketReader reader,
    IRealtimeNotifier realtime,
    TimeProvider clock) : IRequestHandler<ChangeTicketPriorityCommand, TicketSummaryDto>
{
    public async Task<TicketSummaryDto> Handle(ChangeTicketPriorityCommand request, CancellationToken cancellationToken)
    {
        var ticket = await db.Tickets.SingleOrDefaultAsync(t => t.Id == request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Ticket", request.TicketId);

        await authorizer.EnsureAsync(ticket, TicketOperation.Manage);

        var policy = await db.SlaPolicies.SingleAsync(p => p.Priority == request.Priority, cancellationToken);
        ticket.ChangePriority(request.Priority, policy, currentUser.RequireUserId(), clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);

        var summary = await reader.ToSummaryAsync(ticket.Id, ticket.TenantId, cancellationToken);
        await realtime.TicketChangedAsync(ticket.TenantId, summary, cancellationToken);
        return summary;
    }
}
