using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Auth;

public sealed record PortalDto(string Name, string Slug);

/// <summary>Public details a customer sees on a company's portal before signing in.</summary>
public sealed record GetPortalQuery(string Slug) : IRequest<PortalDto>;

internal sealed class GetPortalHandler(IApplicationDbContext db) : IRequestHandler<GetPortalQuery, PortalDto>
{
    public async Task<PortalDto> Handle(GetPortalQuery request, CancellationToken cancellationToken) =>
        await db.Tenants
            .Where(t => t.Slug == request.Slug)
            .Select(t => new PortalDto(t.Name, t.Slug))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Portal", request.Slug);
}
