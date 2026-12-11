using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Features.Auth;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

public sealed class PortalController(ISender sender) : ApiControllerBase(sender)
{
    /// <summary>Public: the company name shown on its customer portal.</summary>
    [HttpGet("{slug}")]
    public Task<PortalDto> Get(string slug, CancellationToken ct) => Sender.Send(new GetPortalQuery(slug), ct);
}
