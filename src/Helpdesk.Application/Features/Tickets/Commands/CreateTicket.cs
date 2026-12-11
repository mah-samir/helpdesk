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

public sealed record CreateTicketCommand(
    string Subject,
    string Description,
    TicketPriority Priority,
    Guid? CategoryId,
    IReadOnlyList<string>? Tags) : IRequest<TicketSummaryDto>, IInvalidatesDashboard;

internal sealed class CreateTicketValidator : AbstractValidator<CreateTicketCommand>
{
    public CreateTicketValidator()
    {
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(10_000);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.Tags).Must(t => t is null || t.Count <= Ticket.MaxTags);
        RuleForEach(x => x.Tags).NotEmpty().MaximumLength(30);
    }
}

internal sealed class CreateTicketHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    TicketReader reader,
    IRealtimeNotifier realtime,
    TimeProvider clock) : IRequestHandler<CreateTicketCommand, TicketSummaryDto>
{
    public async Task<TicketSummaryDto> Handle(CreateTicketCommand request, CancellationToken cancellationToken)
    {
        var tenantId = currentUser.RequireTenantId();

        if (request.CategoryId is { } categoryId && !await db.Categories.AnyAsync(c => c.Id == categoryId, cancellationToken))
        {
            throw RequestValidationException.For("categoryId", "Category does not exist.");
        }

        var tenant = await db.Tenants.SingleAsync(t => t.Id == tenantId, cancellationToken);
        var policy = await db.SlaPolicies.SingleAsync(p => p.Priority == request.Priority, cancellationToken);

        var ticket = Ticket.Create(
            tenantId,
            tenant.IssueTicketNumber(),
            currentUser.RequireUserId(),
            request.Subject,
            request.Description,
            request.Priority,
            request.CategoryId,
            request.Tags ?? [],
            policy,
            clock.GetUtcNow());

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);

        var summary = await reader.ToSummaryAsync(ticket.Id, tenantId, cancellationToken);
        await realtime.TicketChangedAsync(tenantId, summary, cancellationToken);
        return summary;
    }
}
