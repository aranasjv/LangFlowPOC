namespace Langflow.Automation.Infrastructure.Configuration;

public sealed class LangflowGatewayOptions
{
    public const string SectionName = "Langflow";

    public string BaseUrl { get; init; } = "http://langflow:7860";

    public string? ApiKey { get; init; }

    public bool VerifySsl { get; init; } = true;
}
