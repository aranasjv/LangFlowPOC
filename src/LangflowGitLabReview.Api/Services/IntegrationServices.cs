using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using LangflowGitLabReview.Api.Configuration;
using LangflowGitLabReview.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace LangflowGitLabReview.Api.Services;

public sealed class ReviewQueue
{
    private readonly Channel<GitLabWebhookEnvelope> _channel = Channel.CreateUnbounded<GitLabWebhookEnvelope>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    public ValueTask EnqueueAsync(GitLabWebhookEnvelope envelope, CancellationToken cancellationToken) =>
        _channel.Writer.WriteAsync(envelope, cancellationToken);

    public IAsyncEnumerable<GitLabWebhookEnvelope> DequeueAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

public sealed class ConfigurationDiagnostics(
    IOptionsMonitor<GitLabOptions> gitLabOptions,
    IOptionsMonitor<LangflowOptions> langflowOptions,
    IOptionsMonitor<PowerAutomateOptions> powerAutomateOptions,
    IOptionsMonitor<ReviewOptions> reviewOptions)
{
    public ReviewOptions CurrentReviewOptions => reviewOptions.CurrentValue;

    public IReadOnlyList<string> GetMissingCriticalSettings()
    {
        var missing = new List<string>();

        if (string.IsNullOrWhiteSpace(gitLabOptions.CurrentValue.BaseUrl))
        {
            missing.Add("GitLab:BaseUrl");
        }

        if (string.IsNullOrWhiteSpace(gitLabOptions.CurrentValue.PrivateToken))
        {
            missing.Add("GitLab:PrivateToken");
        }

        if (string.IsNullOrWhiteSpace(gitLabOptions.CurrentValue.WebhookSecret))
        {
            missing.Add("GitLab:WebhookSecret");
        }

        if (string.IsNullOrWhiteSpace(langflowOptions.CurrentValue.BaseUrl))
        {
            missing.Add("Langflow:BaseUrl");
        }

        if (string.IsNullOrWhiteSpace(langflowOptions.CurrentValue.FlowId))
        {
            missing.Add("Langflow:FlowId");
        }

        if (string.IsNullOrWhiteSpace(powerAutomateOptions.CurrentValue.FlowUrl))
        {
            missing.Add("PowerAutomate:FlowUrl");
        }

        return missing;
    }
}

public sealed class ReviewProcessingWorker(
    ReviewQueue reviewQueue,
    IServiceScopeFactory scopeFactory,
    ILogger<ReviewProcessingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var envelope in reviewQueue.DequeueAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var orchestrator = scope.ServiceProvider.GetRequiredService<ReviewOrchestrator>();
                await orchestrator.ProcessAsync(envelope, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unhandled exception while processing queued GitLab webhook.");
            }
        }
    }
}

public sealed class ReviewOrchestrator(
    GitLabClient gitLabClient,
    LangflowClient langflowClient,
    PowerAutomateClient powerAutomateClient,
    ReviewPromptBuilder promptBuilder,
    ReviewOutputParser outputParser,
    IOptionsMonitor<ReviewOptions> reviewOptions,
    LangflowGitLabReview.Api.Infrastructure.ReviewAuditDbContext dbContext,
    ILogger<ReviewOrchestrator> logger)
{
    private const string ZeroSha = "0000000000000000000000000000000000000000";

    public async Task ProcessAsync(GitLabWebhookEnvelope envelope, CancellationToken cancellationToken)
    {
        var payload = envelope.Payload;

        if (string.Equals(payload.After, ZeroSha, StringComparison.Ordinal))
        {
            logger.LogInformation("Ignoring branch deletion push event for project {ProjectId}.", payload.ProjectId);
            return;
        }

        var commits = SelectCommits(payload, reviewOptions.CurrentValue.MaxCommitsPerPush);
        if (commits.Count == 0)
        {
            logger.LogInformation("Push event for project {ProjectId} did not include reviewable commits.", payload.ProjectId);
            return;
        }

        foreach (var commit in commits)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var success = false;
            string? errorMessage = null;
            CommitReviewContext? context = null;

            try
            {
                context = await BuildContextAsync(envelope, commit, cancellationToken);
                var prompt = promptBuilder.Build(context);
                var reviewText = await langflowClient.RunReviewAsync(prompt, context.CommitSha, cancellationToken: cancellationToken);
                var reviewResult = outputParser.Parse(reviewText);
                var notificationPayload = CreatePowerAutomatePayload(envelope, context, reviewResult);

                await powerAutomateClient.SendReviewAsync(notificationPayload, cancellationToken);

                logger.LogInformation(
                    "Completed review for commit {CommitSha} in project {ProjectId}.",
                    context.CommitSha,
                    context.ProjectId);
                success = true;
            }
            catch (Exception exception)
            {
                errorMessage = exception.Message;
                logger.LogError(exception, "Failed to review commit {CommitId}.", commit.Id);
            }
            finally
            {
                stopwatch.Stop();
                var audit = new ReviewAudit
                {
                    ProjectName = context?.ProjectName ?? payload.Project?.Name ?? "Unknown",
                    CommitSha = context?.CommitSha ?? commit.Id ?? "Unknown",
                    CommitCount = commits.Count,
                    Success = success,
                    ErrorMessage = errorMessage,
                    DurationMilliseconds = stopwatch.ElapsedMilliseconds
                };
                dbContext.Audits.Add(audit);
                await dbContext.SaveChangesAsync(CancellationToken.None);
            }
        }
    }

    private async Task<CommitReviewContext> BuildContextAsync(
        GitLabWebhookEnvelope envelope,
        GitLabCommit commit,
        CancellationToken cancellationToken)
    {
        var payload = envelope.Payload;
        var commitSha = commit.Id ?? payload.CheckoutSha ?? payload.After;
        if (string.IsNullOrWhiteSpace(commitSha))
        {
            throw new InvalidOperationException("The GitLab webhook did not include a commit SHA.");
        }

        var diffFiles = await gitLabClient.GetCommitDiffAsync(payload.ProjectId, commitSha, cancellationToken);
        var diffSummary = LimitDiffFiles(diffFiles, reviewOptions.CurrentValue.MaxDiffFiles, reviewOptions.CurrentValue.MaxDiffCharacters);

        var commitMessage = (commit.Message ?? payload.Message ?? string.Empty).Trim();
        var commitTitle = FirstNonEmptyLine(commitMessage) ?? $"Commit {commitSha[..Math.Min(8, commitSha.Length)]}";
        var projectName = payload.Project?.Name ?? payload.Repository?.Name ?? payload.ProjectId.ToString(CultureInfo.InvariantCulture);
        var projectPath = payload.Project?.PathWithNamespace ?? projectName;
        var projectWebUrl = payload.Project?.WebUrl ?? payload.Repository?.Homepage;
        var branch = BranchFromRef(payload.Ref);

        return new CommitReviewContext(
            EventName: envelope.EventName ?? payload.EventName ?? payload.ObjectKind ?? "push",
            ProjectId: payload.ProjectId,
            ProjectName: projectName,
            ProjectPathWithNamespace: projectPath,
            ProjectWebUrl: projectWebUrl,
            RepositoryHomepage: payload.Repository?.Homepage,
            Branch: branch,
            Ref: payload.Ref,
            BeforeSha: payload.Before,
            AfterSha: payload.After,
            CommitSha: commitSha,
            CommitShortSha: commitSha[..Math.Min(8, commitSha.Length)],
            CommitTitle: commitTitle,
            CommitMessage: commitMessage,
            AuthorName: commit.Author?.Name ?? payload.UserName ?? "Unknown",
            AuthorEmail: commit.Author?.Email ?? payload.UserEmail,
            CommittedAt: commit.Timestamp,
            CommitUrl: commit.Url ?? BuildCommitUrl(projectWebUrl ?? payload.Repository?.Homepage, commitSha),
            CompareUrl: BuildCompareUrl(projectWebUrl, payload.Before, payload.After),
            PushedBy: payload.UserName,
            DiffFiles: diffSummary.Files,
            DiffTruncated: diffSummary.Truncated,
            TotalDiffCharacters: diffSummary.CharactersConsumed,
            TotalFilesSeen: diffSummary.TotalFilesSeen);
    }

    private static PowerAutomateReviewPayload CreatePowerAutomatePayload(
        GitLabWebhookEnvelope envelope,
        CommitReviewContext context,
        ReviewResult reviewResult) =>
        new(
            EventType: "gitlab.commit.review.completed",
            GeneratedAtUtc: DateTimeOffset.UtcNow,
            GitLab: new PowerAutomateGitLabMetadata(
                context.EventName,
                envelope.EventUuid,
                envelope.WebhookUuid,
                context.ProjectId),
            Project: new PowerAutomateProjectMetadata(
                context.ProjectId,
                context.ProjectName,
                context.ProjectPathWithNamespace,
                context.ProjectWebUrl,
                context.RepositoryHomepage),
            Commit: new PowerAutomateCommitMetadata(
                context.CommitSha,
                context.CommitShortSha,
                context.CommitTitle,
                context.CommitMessage,
                context.Branch,
                context.AuthorName,
                context.AuthorEmail,
                context.CommittedAt,
                context.CommitUrl,
                context.CompareUrl,
                context.PushedBy),
            Review: new PowerAutomateReviewMetadata(
                reviewResult.Verdict,
                reviewResult.Risk,
                reviewResult.Summary,
                reviewResult.Findings,
                reviewResult.Tests,
                reviewResult.BodyMarkdown,
                context.DiffTruncated,
                context.DiffFiles.Count,
                context.TotalFilesSeen,
                context.TotalDiffCharacters));

    private static List<GitLabCommit> SelectCommits(GitLabPushEvent payload, int maxCommitsPerPush)
    {
        if (payload.Commits.Count > 0)
        {
            return payload.Commits.TakeLast(maxCommitsPerPush).ToList();
        }

        var fallbackSha = payload.CheckoutSha ?? payload.After;
        if (string.IsNullOrWhiteSpace(fallbackSha) || string.Equals(fallbackSha, ZeroSha, StringComparison.Ordinal))
        {
            return [];
        }

        return
        [
            new GitLabCommit
            {
                Id = fallbackSha,
                Message = payload.Message,
                Url = BuildCommitUrl(payload.Project?.WebUrl ?? payload.Repository?.Homepage, fallbackSha),
                Author = new GitLabAuthor
                {
                    Name = payload.UserName,
                    Email = payload.UserEmail
                }
            }
        ];
    }

    private static DiffLimitSummary LimitDiffFiles(
        IReadOnlyList<GitLabCommitDiffFile> diffFiles,
        int maxFiles,
        int maxCharacters)
    {
        if (maxFiles <= 0 || maxCharacters <= 0)
        {
            return new DiffLimitSummary([], diffFiles.Count > 0, 0, diffFiles.Count);
        }

        var kept = new List<ReviewableDiffFile>();
        var remainingCharacters = maxCharacters;
        var truncated = diffFiles.Count > maxFiles;

        foreach (var diffFile in diffFiles.Take(maxFiles))
        {
            var body = (diffFile.Diff ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(body))
            {
                body = "[GitLab returned an empty diff body for this file.]";
            }

            if (diffFile.TooLarge)
            {
                body = $"{body}{Environment.NewLine}[GitLab marked this diff as too_large.]";
            }

            if (diffFile.Collapsed)
            {
                body = $"{body}{Environment.NewLine}[GitLab marked this diff as collapsed.]";
            }

            if (body.Length > remainingCharacters)
            {
                if (remainingCharacters <= 0)
                {
                    truncated = true;
                    break;
                }

                body = $"{body[..remainingCharacters].TrimEnd()}{Environment.NewLine}...[diff truncated]";
                truncated = true;
            }

            kept.Add(new ReviewableDiffFile(
                diffFile.OldPath,
                diffFile.NewPath ?? diffFile.OldPath ?? "unknown",
                body,
                diffFile.NewFile,
                diffFile.DeletedFile,
                diffFile.RenamedFile,
                diffFile.TooLarge,
                diffFile.Collapsed));

            remainingCharacters -= body.Length;
            if (remainingCharacters <= 0)
            {
                truncated = true;
                break;
            }
        }

        var consumedCharacters = maxCharacters - Math.Max(remainingCharacters, 0);
        return new DiffLimitSummary(kept, truncated, consumedCharacters, diffFiles.Count);
    }

    private static string BranchFromRef(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
        {
            return "unknown";
        }

        const string prefix = "refs/heads/";
        return reference.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? reference[prefix.Length..]
            : reference.Split('/').Last();
    }

    private static string? FirstNonEmptyLine(string text) =>
        text.Split(Environment.NewLine, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
        ?? text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

    private static string? BuildCommitUrl(string? projectWebUrl, string commitSha) =>
        string.IsNullOrWhiteSpace(projectWebUrl)
            ? null
            : $"{projectWebUrl.TrimEnd('/')}/-/commit/{commitSha}";

    private static string? BuildCompareUrl(string? projectWebUrl, string? beforeSha, string? afterSha)
    {
        if (string.IsNullOrWhiteSpace(projectWebUrl) ||
            string.IsNullOrWhiteSpace(beforeSha) ||
            string.IsNullOrWhiteSpace(afterSha) ||
            string.Equals(beforeSha, ZeroSha, StringComparison.Ordinal))
        {
            return null;
        }

        return $"{projectWebUrl.TrimEnd('/')}/-/compare/{beforeSha}...{afterSha}";
    }

    private sealed record DiffLimitSummary(
        IReadOnlyList<ReviewableDiffFile> Files,
        bool Truncated,
        int CharactersConsumed,
        int TotalFilesSeen);
}

public sealed class GitLabClient(
    HttpClient httpClient,
    IOptionsMonitor<GitLabOptions> options)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<GitLabCommitDiffFile>> GetCommitDiffAsync(
        long projectId,
        string commitSha,
        CancellationToken cancellationToken)
    {
        var currentOptions = options.CurrentValue;
        if (string.IsNullOrWhiteSpace(currentOptions.PrivateToken))
        {
            throw new InvalidOperationException("GitLab:PrivateToken is not configured.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/v4/projects/{Uri.EscapeDataString(projectId.ToString(CultureInfo.InvariantCulture))}/repository/commits/{Uri.EscapeDataString(commitSha)}/diff?unidiff=true");

        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.TryAddWithoutValidation("PRIVATE-TOKEN", currentOptions.PrivateToken);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"GitLab diff request failed with {(int)response.StatusCode}: {body}");
        }

        return JsonSerializer.Deserialize<List<GitLabCommitDiffFile>>(body, JsonOptions) ?? [];
    }
}

public sealed class LangflowClient(
    HttpClient httpClient,
    IOptionsMonitor<LangflowOptions> options)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<string> RunReviewAsync(string prompt, string sessionId, string? flowId = null, CancellationToken cancellationToken = default)
    {
        var currentOptions = options.CurrentValue;
        var targetFlowId = string.IsNullOrWhiteSpace(flowId) ? currentOptions.FlowId : flowId;

        if (string.IsNullOrWhiteSpace(targetFlowId))
        {
            throw new InvalidOperationException("Langflow FlowId is not configured and was not provided.");
        }

        var payload = new
        {
            input_value = prompt,
            input_type = currentOptions.InputType,
            output_type = currentOptions.OutputType,
            output_component = string.Empty,
            session_id = sessionId,
            tweaks = currentOptions.Tweaks.Count > 0 ? currentOptions.Tweaks : null
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/v1/run/{Uri.EscapeDataString(targetFlowId)}");

        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        if (!string.IsNullOrWhiteSpace(currentOptions.ApiKey))
        {
            request.Headers.TryAddWithoutValidation("x-api-key", currentOptions.ApiKey);
        }

        foreach (var globalVariable in currentOptions.GlobalVariables.Where(entry => !string.IsNullOrWhiteSpace(entry.Value)))
        {
            request.Headers.TryAddWithoutValidation(
                $"X-LANGFLOW-GLOBAL-VAR-{globalVariable.Key.ToUpperInvariant()}",
                globalVariable.Value);
        }

        request.Content = JsonContent.Create(payload, options: JsonOptions);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Langflow run request failed with {(int)response.StatusCode}: {body}");
        }

        using var jsonDocument = JsonDocument.Parse(body);
        var extractedText = TryExtractMessage(jsonDocument.RootElement);

        if (string.IsNullOrWhiteSpace(extractedText))
        {
            throw new InvalidOperationException("Langflow returned a response, but no review text could be extracted.");
        }

        return extractedText.Trim();
    }

    private static string? TryExtractMessage(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                if (element.TryGetProperty("message", out var messageElement))
                {
                    if (messageElement.ValueKind == JsonValueKind.String)
                    {
                        return messageElement.GetString();
                    }

                    if (messageElement.ValueKind == JsonValueKind.Object &&
                        messageElement.TryGetProperty("text", out var nestedTextElement) &&
                        nestedTextElement.ValueKind == JsonValueKind.String)
                    {
                        return nestedTextElement.GetString();
                    }
                }

                if (element.TryGetProperty("text", out var textElement) && textElement.ValueKind == JsonValueKind.String)
                {
                    return textElement.GetString();
                }

                foreach (var property in element.EnumerateObject())
                {
                    var value = TryExtractMessage(property.Value);
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value;
                    }
                }

                break;

            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    var value = TryExtractMessage(item);
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value;
                    }
                }

                break;
        }

        return null;
    }
}

public sealed class PowerAutomateClient(
    HttpClient httpClient,
    IOptionsMonitor<PowerAutomateOptions> options)
{
    public async Task SendReviewAsync(PowerAutomateReviewPayload payload, CancellationToken cancellationToken)
    {
        var currentOptions = options.CurrentValue;
        if (string.IsNullOrWhiteSpace(currentOptions.FlowUrl))
        {
            throw new InvalidOperationException("PowerAutomate:FlowUrl is not configured.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, currentOptions.FlowUrl);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        if (!string.IsNullOrWhiteSpace(currentOptions.BearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", currentOptions.BearerToken);
        }

        if (!string.IsNullOrWhiteSpace(currentOptions.HeaderName) &&
            !string.IsNullOrWhiteSpace(currentOptions.HeaderValue))
        {
            request.Headers.TryAddWithoutValidation(currentOptions.HeaderName, currentOptions.HeaderValue);
        }

        request.Content = JsonContent.Create(payload);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Power Automate request failed with {(int)response.StatusCode}: {body}");
        }
    }
}

public sealed class ReviewPromptBuilder
{
    public string Build(CommitReviewContext context)
    {
        var builder = new StringBuilder();

        builder.AppendLine("You are a meticulous senior code reviewer.");
        builder.AppendLine();
        builder.AppendLine("Review the GitLab commit below and focus on correctness, regressions, security, maintainability, and missing tests.");
        builder.AppendLine("Only call out issues you can infer from the diff and metadata provided here.");
        builder.AppendLine("Keep the answer concise and actionable.");
        builder.AppendLine();
        builder.AppendLine("Return exactly this format:");
        builder.AppendLine("Verdict: <APPROVE|WATCH|BLOCK>");
        builder.AppendLine("Risk: <LOW|MEDIUM|HIGH>");
        builder.AppendLine("Summary:");
        builder.AppendLine("<1 to 3 sentences>");
        builder.AppendLine();
        builder.AppendLine("Findings:");
        builder.AppendLine("- <bullet or \"No material issues found in the provided diff.\">");
        builder.AppendLine();
        builder.AppendLine("Tests:");
        builder.AppendLine("- <bullet or \"No additional tests suggested.\">");
        builder.AppendLine();
        builder.AppendLine("Commit metadata:");
        builder.AppendLine($"- Project: {context.ProjectPathWithNamespace}");
        builder.AppendLine($"- Branch: {context.Branch}");
        builder.AppendLine($"- Commit: {context.CommitSha}");
        builder.AppendLine($"- Title: {context.CommitTitle}");
        builder.AppendLine($"- Author: {context.AuthorName} ({context.AuthorEmail ?? "email not provided"})");
        builder.AppendLine($"- Event: {context.EventName}");
        builder.AppendLine($"- Review scope: {(context.DiffTruncated ? "The diff was truncated to fit the prompt budget." : "The diff below is the full diff returned by GitLab.")}");
        builder.AppendLine($"- Files returned by GitLab: {context.TotalFilesSeen}");
        builder.AppendLine($"- Characters reviewed: {context.TotalDiffCharacters}");
        builder.AppendLine();
        builder.AppendLine("Changed files:");

        if (context.DiffFiles.Count == 0)
        {
            builder.AppendLine("- No diff files were returned by GitLab.");
        }
        else
        {
            foreach (var diffFile in context.DiffFiles)
            {
                builder.AppendLine($"- {diffFile.DisplayPath}{FormatFlags(diffFile)}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("Diff:");

        if (context.DiffFiles.Count == 0)
        {
            builder.AppendLine("No diff content was returned by GitLab for this commit.");
        }
        else
        {
            foreach (var diffFile in context.DiffFiles)
            {
                builder.AppendLine($"File: {diffFile.DisplayPath}{FormatFlags(diffFile)}");
                builder.AppendLine("```diff");
                builder.AppendLine(diffFile.Diff);
                builder.AppendLine("```");
                builder.AppendLine();
            }
        }

        return builder.ToString().Trim();
    }

    private static string FormatFlags(ReviewableDiffFile diffFile)
    {
        var flags = new List<string>();

        if (diffFile.NewFile)
        {
            flags.Add("new");
        }

        if (diffFile.DeletedFile)
        {
            flags.Add("deleted");
        }

        if (diffFile.RenamedFile)
        {
            flags.Add("renamed");
        }

        if (diffFile.TooLarge)
        {
            flags.Add("too_large");
        }

        if (diffFile.Collapsed)
        {
            flags.Add("collapsed");
        }

        return flags.Count == 0 ? string.Empty : $" ({string.Join(", ", flags)})";
    }
}

public sealed partial class ReviewOutputParser
{
    public ReviewResult Parse(string responseText)
    {
        var body = responseText.Trim();
        var verdict = ExtractHeading(body, "Verdict", "WATCH").ToUpperInvariant();
        var risk = ExtractHeading(body, "Risk", "MEDIUM").ToUpperInvariant();

        var summary = ExtractSection(body, "Summary");
        if (string.IsNullOrWhiteSpace(summary))
        {
            summary = body.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
                ?? "Review completed.";
        }

        var findings = ExtractBullets(ExtractSection(body, "Findings"), "No material issues found in the provided diff.");
        var tests = ExtractBullets(ExtractSection(body, "Tests"), "No additional tests suggested.");

        return new ReviewResult(verdict, risk, summary, findings, tests, body);
    }

    private static string ExtractHeading(string responseText, string heading, string fallback)
    {
        var match = Regex.Match(
            responseText,
            $"^{Regex.Escape(heading)}:\\s*(.+)$",
            RegexOptions.IgnoreCase | RegexOptions.Multiline);

        return match.Success ? match.Groups[1].Value.Trim() : fallback;
    }

    private static string ExtractSection(string responseText, string sectionName)
    {
        var match = ReviewSectionRegex().Matches(responseText)
            .Cast<Match>()
            .FirstOrDefault(current => string.Equals(current.Groups["name"].Value, sectionName, StringComparison.OrdinalIgnoreCase));

        return match?.Groups["body"].Value.Trim() ?? string.Empty;
    }

    private static IReadOnlyList<string> ExtractBullets(string sectionText, string fallback)
    {
        var bullets = sectionText
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal))
            .Select(line => line[2..].Trim())
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();

        if (bullets.Count > 0)
        {
            return bullets;
        }

        return string.IsNullOrWhiteSpace(sectionText) ? [fallback] : [sectionText.Trim()];
    }

    [GeneratedRegex(@"(?ms)^(?<name>Summary|Findings|Tests):\s*(?<body>.*?)(?=^(?:Summary|Findings|Tests):|\z)")]
    private static partial Regex ReviewSectionRegex();
}

public static class GitLabWebhookValidator
{
    public static bool IsValidSecret(StringValues incomingSecret, string configuredSecret)
    {
        if (string.IsNullOrWhiteSpace(configuredSecret))
        {
            return true;
        }

        return string.Equals(incomingSecret.ToString(), configuredSecret, StringComparison.Ordinal);
    }

    public static bool IsPushEvent(string? eventName, GitLabPushEvent payload)
    {
        if (string.Equals(eventName, "Push Hook", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(eventName, "Push", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return string.Equals(payload.EventName, "push", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(payload.ObjectKind, "push", StringComparison.OrdinalIgnoreCase);
    }
}

public static class HttpClientFactoryHelpers
{
    public static HttpMessageHandler CreateHandler(bool verifySsl)
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.GZip |
                                     System.Net.DecompressionMethods.Deflate |
                                     System.Net.DecompressionMethods.Brotli
        };
        if (!verifySsl)
        {
            handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
        }

        return handler;
    }
}
