using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Features.Dashboard;
using Microsoft.Extensions.Caching.Hybrid;

namespace Helpdesk.Application.Behaviors;

/// <summary>Marker for commands that change numbers shown on the dashboard.</summary>
public interface IInvalidatesDashboard;

/// <summary>After a command marked <see cref="IInvalidatesDashboard"/> succeeds, drops the company's cached dashboard.</summary>
internal sealed class DashboardCacheBehavior<TRequest, TResponse>(HybridCache cache, ICurrentUser currentUser)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var response = await next();

        if (request is IInvalidatesDashboard && currentUser.TenantId is { } tenantId)
        {
            await cache.RemoveByTagAsync(DashboardCache.TagFor(tenantId), cancellationToken);
        }

        return response;
    }
}
