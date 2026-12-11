using FluentValidation;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Tickets.Queries;

/// <summary>The customer portal's list: only tickets the signed-in customer opened.</summary>
public sealed record GetMyTicketsQuery(int Page = 1, int PageSize = 20) : IRequest<PagedResult<TicketSummaryDto>>;

internal sealed class GetMyTicketsValidator : AbstractValidator<GetMyTicketsQuery>
{
    public GetMyTicketsValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PagingExtensions.MaxPageSize);
    }
}

internal sealed class GetMyTicketsHandler(IApplicationDbContext db, ICurrentUser currentUser, TicketReader reader)
    : IRequestHandler<GetMyTicketsQuery, PagedResult<TicketSummaryDto>>
{
    public async Task<PagedResult<TicketSummaryDto>> Handle(GetMyTicketsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var query = db.Tickets.Where(t => t.RequesterId == userId).OrderByDescending(t => t.UpdatedAt);

        var total = await query.CountAsync(cancellationToken);
        var items = await reader.ToSummariesAsync(
            query.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize),
            currentUser.RequireTenantId(),
            cancellationToken);

        return new PagedResult<TicketSummaryDto>(items, request.Page, request.PageSize, total);
    }
}
