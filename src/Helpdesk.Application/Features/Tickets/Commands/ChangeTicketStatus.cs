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

public sealed record ChangeTicketStatusCommand(Guid TicketId, TicketStatus Status) : IRequest<TicketSummaryDto>, IInvalidatesDashboard;

internal sealed class ChangeTicketStatusValidator : AbstractValidator<ChangeTicketStatusCommand>
{
    public ChangeTicketStatusValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
    }
}

internal sealed class ChangeTicketStatusHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    ITicketAuthorizer authorizer,
    TicketReader reader,
    IRealtimeNotifier realtime,
    TimeProvider clock) : IRequestHandler<ChangeTicketStatusCommand, TicketSummaryDto>
{
    public async Task<TicketSummaryDto> Handle(ChangeTicketStatusCommand request, CancellationToken cancellationToken)
    {
        var ticket = await db.Tickets.SingleOrDefaultAsync(t => t.Id == request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Ticket", request.TicketId);

        await authorizer.EnsureAsync(ticket, TicketOperation.Manage);

        ticket.ChangeStatus(request.Status, currentUser.RequireUserId(), clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);

        var summary = await reader.ToSummaryAsync(ticket.Id, ticket.TenantId, cancellationToken);
        await realtime.TicketChangedAsync(ticket.TenantId, summary, cancellationToken);
        return summary;
    }
}
