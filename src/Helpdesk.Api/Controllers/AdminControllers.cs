using Helpdesk.Api.Infrastructure;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Features.Categories;
using Helpdesk.Application.Features.Dashboard;
using Helpdesk.Application.Features.Sla;
using Helpdesk.Application.Features.Team;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[Authorize]
public sealed class CategoriesController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet]
    public Task<IReadOnlyList<CategoryDto>> List(CancellationToken ct) => Sender.Send(new ListCategoriesQuery(), ct);

    [HttpPost]
    [Authorize(Policy = Policies.Admin)]
    public Task<CategoryDto> Create(CreateCategoryCommand command, CancellationToken ct) => Sender.Send(command, ct);
}

[Authorize(Policy = Policies.Staff)]
public sealed class SlaController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet("policies")]
    public Task<IReadOnlyList<SlaPolicyDto>> GetPolicies(CancellationToken ct) => Sender.Send(new GetSlaPoliciesQuery(), ct);

    [HttpPut("policies")]
    [Authorize(Policy = Policies.Admin)]
    public Task<IReadOnlyList<SlaPolicyDto>> Update(UpdateSlaPoliciesCommand command, CancellationToken ct) => Sender.Send(command, ct);
}

[Authorize(Policy = Policies.Staff)]
public sealed class TeamController(ISender sender) : ApiControllerBase(sender)
{
    /// <summary>Agents and admins of the company.</summary>
    [HttpGet]
    public Task<IReadOnlyList<TeamMemberDto>> List(CancellationToken ct) => Sender.Send(new ListTeamQuery(), ct);

    [HttpGet("invitations")]
    [Authorize(Policy = Policies.Admin)]
    public Task<IReadOnlyList<InvitationDto>> Invitations(CancellationToken ct) => Sender.Send(new ListInvitationsQuery(), ct);

    [HttpPost("invitations")]
    [Authorize(Policy = Policies.Admin)]
    public Task<InvitationDto> Invite(InviteAgentCommand command, CancellationToken ct) => Sender.Send(command, ct);
}

[Authorize(Policy = Policies.Staff)]
public sealed class DashboardController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet]
    public Task<DashboardDto> Get(CancellationToken ct) => Sender.Send(new GetDashboardQuery(), ct);
}
