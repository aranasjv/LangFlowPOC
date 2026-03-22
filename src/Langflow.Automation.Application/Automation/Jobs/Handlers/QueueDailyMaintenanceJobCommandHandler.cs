using Langflow.Automation.Application.Abstractions;
using MediatR;

namespace Langflow.Automation.Application.Automation.Jobs.Handlers;

public sealed class QueueDailyMaintenanceJobCommandHandler(
    IAutomationJobDispatcher jobDispatcher) : IRequestHandler<QueueDailyMaintenanceJobCommand, QueuedJobDto>
{
    public Task<QueuedJobDto> Handle(QueueDailyMaintenanceJobCommand request, CancellationToken cancellationToken)
    {
        var jobId = jobDispatcher.EnqueueDailyMaintenance();
        return Task.FromResult(new QueuedJobDto("queued", jobId));
    }
}
