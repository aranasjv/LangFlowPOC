using MediatR;

namespace Langflow.Automation.Application.Automation.Flows.Commands;

public sealed record CloneAutomationFlowCommand(
    string TemplateFlowId,
    string? Name,
    string? Description) : IRequest<FlowOperationDto>;
