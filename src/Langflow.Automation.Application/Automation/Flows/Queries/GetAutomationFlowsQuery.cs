using MediatR;

namespace Langflow.Automation.Application.Automation.Flows.Queries;

public sealed record GetAutomationFlowsQuery(
    bool IncludeExamples) : IRequest<IReadOnlyList<FlowDto>>;
