using Langflow.Automation.Application.Abstractions;

namespace Langflow.Automation.Application.UseCases;

public sealed class AutomationJobsService(IAutomationJobDispatcher dispatcher)
{
    public string TriggerDailyMaintenance() => dispatcher.EnqueueDailyMaintenance();
}
