using Langflow.Automation.Application.Automation.Flows.Commands;
using Langflow.Automation.Application.UseCases;
using Langflow.Automation.Domain.Flows;
using MapsterMapper;
using MediatR;

namespace Langflow.Automation.Application.Automation.Flows.Handlers;

public sealed class CloneAutomationFlowCommandHandler(
    FlowAutomationService flowService,
    IMapper mapper) : IRequestHandler<CloneAutomationFlowCommand, FlowOperationDto>
{
    public async Task<FlowOperationDto> Handle(CloneAutomationFlowCommand request, CancellationToken cancellationToken)
    {
        var result = await flowService.CloneFromTemplateAsync(
            new CloneFlowFromTemplateCommand(
                request.TemplateFlowId,
                request.Name,
                request.Description),
            cancellationToken);

        return new FlowOperationDto(
            result.Success,
            result.Message,
            result.Value is null ? null : mapper.Map<FlowDto>(result.Value));
    }
}
