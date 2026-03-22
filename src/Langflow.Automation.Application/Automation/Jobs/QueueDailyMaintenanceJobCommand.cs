using MediatR;

namespace Langflow.Automation.Application.Automation.Jobs;

public sealed record QueueDailyMaintenanceJobCommand() : IRequest<QueuedJobDto>;

public sealed record QueuedJobDto(
    string Status,
    string JobId);
