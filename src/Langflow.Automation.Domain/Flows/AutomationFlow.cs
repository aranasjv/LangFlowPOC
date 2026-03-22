namespace Langflow.Automation.Domain.Flows;

public sealed record AutomationFlow(
    string Id,
    string Name,
    string? Description,
    string? UpdatedAt,
    string? FolderId,
    bool IsExample = false);
