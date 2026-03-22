using System.Text.Json.Serialization;

namespace LangflowGitLabReview.Api.Models;

public sealed class GitLabPushEvent
{
    [JsonPropertyName("object_kind")]
    public string? ObjectKind { get; set; }

    [JsonPropertyName("event_name")]
    public string? EventName { get; set; }

    [JsonPropertyName("before")]
    public string? Before { get; set; }

    [JsonPropertyName("after")]
    public string? After { get; set; }

    [JsonPropertyName("ref")]
    public string? Ref { get; set; }

    [JsonPropertyName("checkout_sha")]
    public string? CheckoutSha { get; set; }

    [JsonPropertyName("project_id")]
    public long ProjectId { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("user_name")]
    public string? UserName { get; set; }

    [JsonPropertyName("user_email")]
    public string? UserEmail { get; set; }

    [JsonPropertyName("project")]
    public GitLabProject? Project { get; set; }

    [JsonPropertyName("repository")]
    public GitLabRepository? Repository { get; set; }

    [JsonPropertyName("commits")]
    public List<GitLabCommit> Commits { get; set; } = [];
}

public sealed class GitLabProject
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("path_with_namespace")]
    public string? PathWithNamespace { get; set; }

    [JsonPropertyName("web_url")]
    public string? WebUrl { get; set; }
}

public sealed class GitLabRepository
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("homepage")]
    public string? Homepage { get; set; }
}

public sealed class GitLabCommit
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("timestamp")]
    public string? Timestamp { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("author")]
    public GitLabAuthor? Author { get; set; }
}

public sealed class GitLabAuthor
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }
}

public sealed class GitLabCommitDiffFile
{
    [JsonPropertyName("old_path")]
    public string? OldPath { get; set; }

    [JsonPropertyName("new_path")]
    public string? NewPath { get; set; }

    [JsonPropertyName("diff")]
    public string? Diff { get; set; }

    [JsonPropertyName("new_file")]
    public bool NewFile { get; set; }

    [JsonPropertyName("deleted_file")]
    public bool DeletedFile { get; set; }

    [JsonPropertyName("renamed_file")]
    public bool RenamedFile { get; set; }

    [JsonPropertyName("too_large")]
    public bool TooLarge { get; set; }

    [JsonPropertyName("collapsed")]
    public bool Collapsed { get; set; }
}

