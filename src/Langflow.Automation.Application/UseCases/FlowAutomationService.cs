using Langflow.Automation.Application.Abstractions;
using Langflow.Automation.Domain.Common;
using Langflow.Automation.Domain.Flows;

namespace Langflow.Automation.Application.UseCases;

public sealed class FlowAutomationService(ILangflowFlowGateway gateway)
{
    public Task<IReadOnlyList<AutomationFlow>> ListAsync(
        bool includeExamples,
        CancellationToken cancellationToken) =>
        gateway.ListFlowsAsync(includeExamples, cancellationToken);

    public Task<OperationResult<AutomationFlow>> CreateAsync(
        CreateFlowCommand command,
        CancellationToken cancellationToken) =>
        gateway.CreateFlowAsync(command, cancellationToken);

    public Task<OperationResult<AutomationFlow>> CloneFromTemplateAsync(
        CloneFlowFromTemplateCommand command,
        CancellationToken cancellationToken) =>
        gateway.CloneFromTemplateAsync(command, cancellationToken);
}
