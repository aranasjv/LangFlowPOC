namespace LangflowGitLabReview.Api.Configuration;

public sealed class GitLabOptions
{
    public const string SectionName = "GitLab";

    public string BaseUrl { get; set; } = string.Empty;

    public string PrivateToken { get; set; } = string.Empty;

    public string WebhookSecret { get; set; } = string.Empty;

    public bool VerifySsl { get; set; } = true;
}

public sealed class LangflowOptions
{
    public const string SectionName = "Langflow";

    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string FlowId { get; set; } = string.Empty;

    public string InputType { get; set; } = "chat";

    public string OutputType { get; set; } = "chat";

    public bool VerifySsl { get; set; } = true;

    public Dictionary<string, string> GlobalVariables { get; set; } = [];

    public Dictionary<string, Dictionary<string, string>> Tweaks { get; set; } = [];
}

public sealed class PowerAutomateOptions
{
    public const string SectionName = "PowerAutomate";

    public string FlowUrl { get; set; } = string.Empty;

    public string BearerToken { get; set; } = string.Empty;

    public string HeaderName { get; set; } = string.Empty;

    public string HeaderValue { get; set; } = string.Empty;

    public bool VerifySsl { get; set; } = true;
}

public sealed class ReviewOptions
{
    public const string SectionName = "Review";

    public int MaxCommitsPerPush { get; set; } = 3;

    public int MaxDiffFiles { get; set; } = 20;

    public int MaxDiffCharacters { get; set; } = 25000;

    public int RequestTimeoutSeconds { get; set; } = 60;
}

public sealed class HangfireOptions
{
    public const string SectionName = "Hangfire";

    public bool Enabled { get; set; } = true;

    // Default: every day at 09:00 UTC.
    public string DailyCron { get; set; } = "0 9 * * *";

    public string TimeZoneId { get; set; } = "UTC";

    public string MongoConnectionString { get; set; } = "mongodb://hangfire-mongo:27017";

    public string MongoDatabase { get; set; } = "hangfire";
}

public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    public List<string> AllowedOrigins { get; set; } = ["http://localhost:3001"];
}
