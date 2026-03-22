namespace LangflowGitLabReview.Api.Models;

public sealed record FlowSummary(
    string Id,
    string Name,
    string? Description,
    string? UpdatedAt,
    string? FolderId,
    bool IsExample);

public sealed record CreateFlowInput(
    string Name,
    string? Description);

public sealed record CreateFlowFromTemplateInput(
    string TemplateFlowId,
    string? Name,
    string? Description);

public sealed record FlowOperationResult(
    bool Success,
    string Message,
    FlowSummary? Flow);
