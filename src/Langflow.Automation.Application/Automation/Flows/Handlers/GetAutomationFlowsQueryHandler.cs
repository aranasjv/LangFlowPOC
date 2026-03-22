using Langflow.Automation.Application.Automation.Flows.Queries;
using Langflow.Automation.Application.UseCases;
using MapsterMapper;
using MediatR;

namespace Langflow.Automation.Application.Automation.Flows.Handlers;

public sealed class GetAutomationFlowsQueryHandler(
    FlowAutomationService flowService,
    IMapper mapper) : IRequestHandler<GetAutomationFlowsQuery, IReadOnlyList<FlowDto>>
{
    public async Task<IReadOnlyList<FlowDto>> Handle(GetAutomationFlowsQuery request, CancellationToken cancellationToken)
    {
        var flows = await flowService.ListAsync(request.IncludeExamples, cancellationToken);
        return mapper.Map<IReadOnlyList<FlowDto>>(flows);
    }
}
