using Helpdesk.Domain.Tickets;

namespace Helpdesk.Application.Features.Tickets;

public sealed record TicketSummaryDto(
    Guid Id,
    int Number,
    string Subject,
    TicketStatus Status,
    TicketPriority Priority,
    SlaState SlaState,
    Guid? CategoryId,
    string? CategoryName,
    IReadOnlyList<string> Tags,
    Guid RequesterId,
    string RequesterName,
    Guid? AssigneeId,
    string? AssigneeName,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? DueAt);

public sealed record TicketMessageDto(
    Guid Id,
    Guid AuthorId,
    string AuthorName,
    bool AuthorIsStaff,
    string Body,
    bool IsInternal,
    DateTimeOffset CreatedAt);

public sealed record TicketEventDto(
    Guid Id,
    TicketEventType Type,
    string? ActorName,
    string? FromValue,
    string? ToValue,
    DateTimeOffset OccurredAt);

public sealed record TicketDetailsDto(
    TicketSummaryDto Summary,
    string Description,
    DateTimeOffset FirstResponseDueAt,
    DateTimeOffset ResolutionDueAt,
    DateTimeOffset? FirstRespondedAt,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset? ClosedAt,
    IReadOnlyList<TicketStatus> NextStatuses,
    IReadOnlyList<TicketMessageDto> Messages,
    IReadOnlyList<TicketEventDto> History);
