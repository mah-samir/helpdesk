using System.Net;
using FluentValidation;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Abstractions.Services;
using Helpdesk.Application.Behaviors;
using Helpdesk.Application.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Tickets.Commands;

/// <summary>A public reply, or an internal note when <see cref="IsInternal"/> is true (agents only).</summary>
public sealed record AddTicketMessageCommand(Guid TicketId, string Body, bool IsInternal) : IRequest<TicketMessageDto>, IInvalidatesDashboard;

internal sealed class AddTicketMessageValidator : AbstractValidator<AddTicketMessageCommand>
{
    public AddTicketMessageValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.Body).NotEmpty().MaximumLength(10_000);
    }
}

internal sealed class AddTicketMessageHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    ITicketAuthorizer authorizer,
    IIdentityService identity,
    TicketReader reader,
    IRealtimeNotifier realtime,
    IEmailSender email,
    IAppLinks links,
    TimeProvider clock) : IRequestHandler<AddTicketMessageCommand, TicketMessageDto>
{
    public async Task<TicketMessageDto> Handle(AddTicketMessageCommand request, CancellationToken cancellationToken)
    {
        var ticket = await db.Tickets.SingleOrDefaultAsync(t => t.Id == request.TicketId, cancellationToken)
            ?? throw new NotFoundException("Ticket", request.TicketId);

        await authorizer.EnsureAsync(ticket, request.IsInternal ? TicketOperation.Manage : TicketOperation.Reply);

        var tenantId = currentUser.RequireTenantId();
        var authorId = currentUser.RequireUserId();
        var message = ticket.AddMessage(authorId, currentUser.IsStaff, request.Body, request.IsInternal, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);

        var author = await identity.FindByIdAsync(authorId, cancellationToken);
        var dto = new TicketMessageDto(message.Id, authorId, author?.FullName ?? "?", currentUser.IsStaff, message.Body, message.IsInternal, message.CreatedAt);

        await realtime.MessageAddedAsync(tenantId, ticket.Id, dto, cancellationToken);
        await realtime.TicketChangedAsync(tenantId, await reader.ToSummaryAsync(ticket.Id, tenantId, cancellationToken), cancellationToken);

        if (currentUser.IsStaff && !message.IsInternal && await identity.FindByIdAsync(ticket.RequesterId, cancellationToken) is { } requester)
        {
            await email.SendAsync(
                requester.Email,
                $"New reply on ticket #{ticket.Number}: {ticket.Subject}",
                $"<p>{WebUtility.HtmlEncode(dto.AuthorName)} replied:</p><blockquote>{WebUtility.HtmlEncode(message.Body)}</blockquote>" +
                $"<p><a href=\"{links.Ticket(ticket.Id)}\">View the ticket</a></p>",
                cancellationToken);
        }

        return dto;
    }
}
