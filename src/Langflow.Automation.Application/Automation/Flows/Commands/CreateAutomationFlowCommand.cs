using MediatR;

namespace Langflow.Automation.Application.Automation.Flows.Commands;

public sealed record CreateAutomationFlowCommand(
    string Name,
    string? Description) : IRequest<FlowOperationDto>;
