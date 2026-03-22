using Hangfire;
using Langflow.Automation.Application.Abstractions;
using LangflowGitLabReview.Api.Jobs;

namespace LangflowGitLabReview.Api.Services;

public sealed class HangfireJobDispatcher(IBackgroundJobClient jobs) : IAutomationJobDispatcher
{
    public string EnqueueDailyMaintenance() =>
        jobs.Enqueue<DailyReviewBotJob>(job => job.RunAsync(CancellationToken.None));
}
