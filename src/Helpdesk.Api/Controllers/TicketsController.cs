using Helpdesk.Api.Infrastructure;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Common;
using Helpdesk.Application.Features.Tickets;
using Helpdesk.Application.Features.Tickets.Commands;
using Helpdesk.Application.Features.Tickets.Queries;
using Helpdesk.Domain.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

public sealed record AddMessageRequest(string Body, bool IsInternal = false);

public sealed record ChangeStatusRequest(TicketStatus Status);

public sealed record ChangePriorityRequest(TicketPriority Priority);

public sealed record AssignRequest(Guid? AssigneeId);

[Authorize]
public sealed class TicketsController(ISender sender) : ApiControllerBase(sender)
{
    /// <summary>The agent queue, with paging, filters and sorting.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.Staff)]
    public Task<PagedResult<TicketSummaryDto>> Queue([FromQuery] GetTicketQueueQuery query, CancellationToken ct) =>
        Sender.Send(query, ct);

    /// <summary>Tickets the signed-in customer opened.</summary>
    [HttpGet("mine")]
    [Authorize(Policy = Policies.Customer)]
    public Task<PagedResult<TicketSummaryDto>> Mine([FromQuery] GetMyTicketsQuery query, CancellationToken ct) =>
        Sender.Send(query, ct);

    [HttpGet("{id:guid}")]
    public Task<TicketDetailsDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetTicketDetailsQuery(id), ct);

    [HttpPost]
    public async Task<ActionResult<TicketSummaryDto>> Create(CreateTicketCommand command, CancellationToken ct)
    {
        var ticket = await Sender.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id = ticket.Id }, ticket);
    }

    /// <summary>Adds a public reply. Agents can set isInternal to add a note customers never see.</summary>
    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult<TicketMessageDto>> AddMessage(Guid id, AddMessageRequest request, CancellationToken ct) =>
        Ok(await Sender.Send(new AddTicketMessageCommand(id, request.Body, request.IsInternal), ct));

    [HttpPut("{id:guid}/status")]
    [Authorize(Policy = Policies.Staff)]
    public Task<TicketSummaryDto> ChangeStatus(Guid id, ChangeStatusRequest request, CancellationToken ct) =>
        Sender.Send(new ChangeTicketStatusCommand(id, request.Status), ct);

    [HttpPut("{id:guid}/priority")]
    [Authorize(Policy = Policies.Staff)]
    public Task<TicketSummaryDto> ChangePriority(Guid id, ChangePriorityRequest request, CancellationToken ct) =>
        Sender.Send(new ChangeTicketPriorityCommand(id, request.Priority), ct);

    [HttpPut("{id:guid}/assignee")]
    [Authorize(Policy = Policies.Staff)]
    public Task<TicketSummaryDto> Assign(Guid id, AssignRequest request, CancellationToken ct) =>
        Sender.Send(new AssignTicketCommand(id, request.AssigneeId), ct);
}
