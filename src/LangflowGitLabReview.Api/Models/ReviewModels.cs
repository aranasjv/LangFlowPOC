namespace LangflowGitLabReview.Api.Models;

public sealed record GitLabWebhookEnvelope(
    GitLabPushEvent Payload,
    string? EventName,
    string? EventUuid,
    string? WebhookUuid);

public sealed record ReviewableDiffFile(
    string? OldPath,
    string NewPath,
    string Diff,
    bool NewFile,
    bool DeletedFile,
    bool RenamedFile,
    bool TooLarge,
    bool Collapsed)
{
    public string DisplayPath => string.IsNullOrWhiteSpace(NewPath) ? OldPath ?? "unknown" : NewPath;
}

public sealed record CommitReviewContext(
    string EventName,
    long ProjectId,
    string ProjectName,
    string ProjectPathWithNamespace,
    string? ProjectWebUrl,
    string? RepositoryHomepage,
    string Branch,
    string? Ref,
    string? BeforeSha,
    string? AfterSha,
    string CommitSha,
    string CommitShortSha,
    string CommitTitle,
    string CommitMessage,
    string AuthorName,
    string? AuthorEmail,
    string? CommittedAt,
    string? CommitUrl,
    string? CompareUrl,
    string? PushedBy,
    IReadOnlyList<ReviewableDiffFile> DiffFiles,
    bool DiffTruncated,
    int TotalDiffCharacters,
    int TotalFilesSeen);

public sealed record ReviewResult(
    string Verdict,
    string Risk,
    string Summary,
    IReadOnlyList<string> Findings,
    IReadOnlyList<string> Tests,
    string BodyMarkdown);

public sealed record PowerAutomateReviewPayload(
    string EventType,
    DateTimeOffset GeneratedAtUtc,
    PowerAutomateGitLabMetadata GitLab,
    PowerAutomateProjectMetadata Project,
    PowerAutomateCommitMetadata Commit,
    PowerAutomateReviewMetadata Review);

public sealed record PowerAutomateGitLabMetadata(
    string EventName,
    string? EventUuid,
    string? WebhookUuid,
    long ProjectId);

public sealed record PowerAutomateProjectMetadata(
    long Id,
    string Name,
    string PathWithNamespace,
    string? WebUrl,
    string? RepositoryHomepage);

public sealed record PowerAutomateCommitMetadata(
    string Sha,
    string ShortSha,
    string Title,
    string Message,
    string Branch,
    string AuthorName,
    string? AuthorEmail,
    string? CommittedAt,
    string? CommitUrl,
    string? CompareUrl,
    string? PushedBy);

public sealed record PowerAutomateReviewMetadata(
    string Verdict,
    string Risk,
    string Summary,
    IReadOnlyList<string> Findings,
    IReadOnlyList<string> Tests,
    string BodyMarkdown,
    bool DiffTruncated,
    int FilesReviewed,
    int FilesReturnedByGitLab,
    int CharactersReviewed);

