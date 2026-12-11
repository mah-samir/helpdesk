using System.Threading.RateLimiting;
using Helpdesk.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Helpdesk.Api.Infrastructure;

public static class RateLimits
{
    public const string Auth = "auth";

    /// <summary>Sign-in endpoints allow a burst per client IP, to slow down password guessing.</summary>
    public static IServiceCollection AddHelpdeskRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var permitLimit = configuration.GetValue("RateLimiting:AuthPermitsPerMinute", defaultValue: 10);

        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Auth, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = TimeSpan.FromMinutes(1) }));

            options.OnRejected = async (context, ct) =>
            {
                var problem = new ProblemDetails { Status = StatusCodes.Status429TooManyRequests, Title = Text.Get("rate_limited", "Too many requests.") };
                problem.Extensions["code"] = "rate_limited";
                await context.HttpContext.Response.WriteAsJsonAsync(problem, ct);
            };
        });
    }
}
