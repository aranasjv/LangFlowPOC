using Hangfire.Dashboard;
using Langflow.Automation.Application.UseCases;
using LangflowGitLabReview.Api.Configuration;
using LangflowGitLabReview.Api.Services;
using Microsoft.Extensions.Options;

namespace LangflowGitLabReview.Api.Jobs;

public sealed class DailyReviewBotJob(
    ConfigurationDiagnostics diagnostics,
    FlowAutomationService flowAutomationService,
    IOptionsMonitor<LangflowOptions> langflowOptions,
    ILogger<DailyReviewBotJob> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting daily review-bot maintenance job.");

        var missing = diagnostics.GetMissingCriticalSettings();
        if (missing.Count > 0)
        {
            logger.LogWarning(
                "Daily job detected missing configuration values: {MissingValues}",
                string.Join(", ", missing));
            return;
        }

        // Connectivity check to Langflow flow API to validate auth and service availability.
        var flowCount = (await flowAutomationService.ListAsync(includeExamples: false, cancellationToken)).Count;
        logger.LogInformation("Daily job succeeded. Langflow returned {FlowCount} flows.", flowCount);
    }
}

public sealed class AllowAllHangfireDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context) => true;
}
