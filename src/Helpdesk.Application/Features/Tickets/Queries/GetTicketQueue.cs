using FluentValidation;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Common;
using Helpdesk.Domain.Tickets;

namespace Helpdesk.Application.Features.Tickets.Queries;

public enum TicketSort
{
    UpdatedAt,
    CreatedAt,
    Priority,
    DueAt,
    Number,
}

/// <summary>
/// The agent queue. Paging, filtering and sorting all happen in SQL.
/// <see cref="Assignee"/> takes "me", "unassigned" or a user id.
/// When no status is given, closed tickets are left out.
/// </summary>
public sealed record GetTicketQueueQuery(
    int Page = 1,
    int PageSize = 20,
    TicketStatus? Status = null,
    TicketPriority? Priority = null,
    SlaState? Sla = null,
    Guid? CategoryId = null,
    string? Assignee = null,
    string? Search = null,
    TicketSort Sort = TicketSort.UpdatedAt,
    bool Descending = true) : IRequest<PagedResult<TicketSummaryDto>>;

internal sealed class GetTicketQueueValidator : AbstractValidator<GetTicketQueueQuery>
{
    public GetTicketQueueValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PagingExtensions.MaxPageSize);
        RuleFor(x => x.Search).MaximumLength(100);
        RuleFor(x => x.Assignee)
            .Must(a => a is null or "me" or "unassigned" || Guid.TryParse(a, out _))
            .WithMessage("Assignee must be 'me', 'unassigned' or a user id.");
    }
}

internal sealed class GetTicketQueueHandler(IApplicationDbContext db, ICurrentUser currentUser, TicketReader reader)
    : IRequestHandler<GetTicketQueueQuery, PagedResult<TicketSummaryDto>>
{
    public async Task<PagedResult<TicketSummaryDto>> Handle(GetTicketQueueQuery request, CancellationToken cancellationToken)
    {
        IQueryable<Ticket> query = db.Tickets;

        query = request.Status is { } status
            ? query.Where(t => t.Status == status)
            : query.Where(t => t.Status != TicketStatus.Closed);

        if (request.Priority is { } priority)
        {
            query = query.Where(t => t.Priority == priority);
        }

        if (request.Sla is { } sla)
        {
            query = query.Where(t => t.SlaState == sla);
        }

        if (request.CategoryId is { } categoryId)
        {
            query = query.Where(t => t.CategoryId == categoryId);
        }

        query = request.Assignee switch
        {
            null => query,
            "me" => query.Where(t => t.AssigneeId == currentUser.UserId),
            "unassigned" => query.Where(t => t.AssigneeId == null),
            var id => query.Where(t => t.AssigneeId == Guid.Parse(id)),
        };

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().TrimStart('#');
            query = int.TryParse(term, out var number)
                ? query.Where(t => t.Number == number || t.Subject.Contains(term))
                : query.Where(t => t.Subject.Contains(term));
        }

        query = (request.Sort, request.Descending) switch
        {
            (TicketSort.CreatedAt, true) => query.OrderByDescending(t => t.CreatedAt),
            (TicketSort.CreatedAt, false) => query.OrderBy(t => t.CreatedAt),
            (TicketSort.Priority, true) => query.OrderByDescending(t => t.Priority).ThenBy(t => t.CreatedAt),
            (TicketSort.Priority, false) => query.OrderBy(t => t.Priority).ThenBy(t => t.CreatedAt),
            (TicketSort.DueAt, true) => query.OrderByDescending(t => t.FirstRespondedAt == null ? t.FirstResponseDueAt : t.ResolutionDueAt),
            (TicketSort.DueAt, false) => query.OrderBy(t => t.FirstRespondedAt == null ? t.FirstResponseDueAt : t.ResolutionDueAt),
            (TicketSort.Number, true) => query.OrderByDescending(t => t.Number),
            (TicketSort.Number, false) => query.OrderBy(t => t.Number),
            (_, true) => query.OrderByDescending(t => t.UpdatedAt),
            (_, false) => query.OrderBy(t => t.UpdatedAt),
        };

        var total = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(query, cancellationToken);
        var page = query.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize);
        var items = await reader.ToSummariesAsync(page, currentUser.RequireTenantId(), cancellationToken);

        return new PagedResult<TicketSummaryDto>(items, request.Page, request.PageSize, total);
    }
}
