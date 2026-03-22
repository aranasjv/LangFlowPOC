namespace Langflow.Automation.Domain.Flows;

public sealed record CreateFlowCommand(
    string Name,
    string? Description);

public sealed record CloneFlowFromTemplateCommand(
    string TemplateFlowId,
    string? Name,
    string? Description);
