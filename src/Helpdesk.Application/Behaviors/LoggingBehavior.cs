using System.Diagnostics;
using Helpdesk.Application.Abstractions.Messaging;
using Microsoft.Extensions.Logging;

namespace Helpdesk.Application.Behaviors;

/// <summary>Logs each request's name and how long it took, and warns about slow ones.</summary>
internal sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private static readonly TimeSpan SlowThreshold = TimeSpan.FromMilliseconds(500);

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var name = typeof(TRequest).Name;
        var started = Stopwatch.GetTimestamp();

        var response = await next();

        var elapsed = Stopwatch.GetElapsedTime(started);
        if (elapsed > SlowThreshold)
        {
            logger.LogWarning("Slow request {RequestName} took {ElapsedMs} ms", name, (int)elapsed.TotalMilliseconds);
        }
        else
        {
            logger.LogDebug("Handled {RequestName} in {ElapsedMs} ms", name, (int)elapsed.TotalMilliseconds);
        }

        return response;
    }
}
