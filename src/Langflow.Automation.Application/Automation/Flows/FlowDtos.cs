namespace Langflow.Automation.Application.Automation.Flows;

public sealed record FlowDto(
    string Id,
    string Name,
    string? Description,
    string? UpdatedAt,
    string? FolderId,
    bool IsExample);

public sealed record FlowOperationDto(
    bool Success,
    string Message,
    FlowDto? Flow);
