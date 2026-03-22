using Langflow.Automation.Application.Automation.Flows.Commands;
using Langflow.Automation.Application.UseCases;
using Langflow.Automation.Domain.Flows;
using MapsterMapper;
using MediatR;

namespace Langflow.Automation.Application.Automation.Flows.Handlers;

public sealed class CreateAutomationFlowCommandHandler(
    FlowAutomationService flowService,
    IMapper mapper) : IRequestHandler<CreateAutomationFlowCommand, FlowOperationDto>
{
    public async Task<FlowOperationDto> Handle(CreateAutomationFlowCommand request, CancellationToken cancellationToken)
    {
        var result = await flowService.CreateAsync(
            new CreateFlowCommand(request.Name, request.Description),
            cancellationToken);

        return new FlowOperationDto(
            result.Success,
            result.Message,
            result.Value is null ? null : mapper.Map<FlowDto>(result.Value));
    }
}
