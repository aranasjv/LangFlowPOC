namespace LangflowGitLabReview.Api.Models;

public sealed record ReviewAudit
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    
    public required string ProjectName { get; init; }
    public required string CommitSha { get; init; }
    public int CommitCount { get; init; }
    
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public long DurationMilliseconds { get; init; }
}
