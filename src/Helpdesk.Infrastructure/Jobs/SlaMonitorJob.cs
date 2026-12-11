using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Features.Sla;
using Quartz;

namespace Helpdesk.Infrastructure.Jobs;

/// <summary>
/// Runs every minute (see DependencyInjection). Quartz creates a new DI scope per run, and
/// [DisallowConcurrentExecution] stops a slow run from overlapping the next one.
/// </summary>
[DisallowConcurrentExecution]
internal sealed class SlaMonitorJob(ISender sender) : IJob
{
    public static readonly JobKey Key = new("sla-monitor");

    public Task Execute(IJobExecutionContext context) => sender.Send(new EvaluateSlaCommand(), context.CancellationToken);
}
