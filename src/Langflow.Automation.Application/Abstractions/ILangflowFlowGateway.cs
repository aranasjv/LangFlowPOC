using Langflow.Automation.Domain.Common;
using Langflow.Automation.Domain.Flows;

namespace Langflow.Automation.Application.Abstractions;

public interface ILangflowFlowGateway
{
    Task<IReadOnlyList<AutomationFlow>> ListFlowsAsync(bool includeExamples, CancellationToken cancellationToken);

    Task<OperationResult<AutomationFlow>> CreateFlowAsync(CreateFlowCommand command, CancellationToken cancellationToken);

    Task<OperationResult<AutomationFlow>> CloneFromTemplateAsync(CloneFlowFromTemplateCommand command, CancellationToken cancellationToken);
}
