using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Auth;

public sealed record GetCurrentUserQuery : IRequest<CurrentUserDto>;

internal sealed class GetCurrentUserHandler(ICurrentUser currentUser, IIdentityService identity, IApplicationDbContext db)
    : IRequestHandler<GetCurrentUserQuery, CurrentUserDto>
{
    public async Task<CurrentUserDto> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var user = await identity.FindByIdAsync(currentUser.RequireUserId(), cancellationToken)
            ?? throw new UnauthorizedException();

        var tenant = await db.Tenants.AsNoTracking().SingleAsync(t => t.Id == user.TenantId, cancellationToken);
        return new CurrentUserDto(user.Id, user.Email, user.FullName, user.Role, tenant.Id, tenant.Name, tenant.Slug);
    }
}
