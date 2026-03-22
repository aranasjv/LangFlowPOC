using Langflow.Automation.Application.Automation.Flows.Commands;
using Langflow.Automation.Application.Automation.Flows.Queries;
using Langflow.Automation.Application.Automation.Jobs;
using LangflowGitLabReview.Api.Configuration;
using LangflowGitLabReview.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LangflowGitLabReview.Api.Controllers;

[Route("api/langflow")]
public sealed class LangflowController(IOptionsMonitor<LangflowOptions> options) : ApiControllerBase
{
    [HttpGet("config")]
    public IActionResult GetConfig()
    {
        var current = options.CurrentValue;
        return Ok(new
        {
            baseUrl = current.BaseUrl,
            browserUrl = ResolveLangflowBrowserUrl(current.BaseUrl),
            flowId = current.FlowId,
            hasApiKey = !string.IsNullOrWhiteSpace(current.ApiKey)
        });
    }

    [HttpGet("flows")]
    public async Task<IActionResult> GetFlows([FromQuery] bool includeExamples = false, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await Mediator.Send(new GetAutomationFlowsQuery(includeExamples), cancellationToken);

            return Ok(result.Select(flow => new FlowSummary(
                flow.Id,
                flow.Name,
                flow.Description,
                flow.UpdatedAt,
                flow.FolderId,
                flow.IsExample)));
        }
        catch (HttpRequestException exception)
        {
            return Problem(
                title: "Failed to load flows from Langflow.",
                detail: exception.Message,
                statusCode: StatusCodes.Status502BadGateway);
        }
    }

    [HttpPost("flows")]
    public async Task<IActionResult> CreateFlow([FromBody] CreateFlowInput input, CancellationToken cancellationToken)
    {
        try
        {
            var result = await Mediator.Send(new CreateAutomationFlowCommand(input.Name, input.Description), cancellationToken);
            var payload = new FlowOperationResult(
                result.Success,
                result.Message,
                result.Flow is null ? null : new FlowSummary(
                    result.Flow.Id,
                    result.Flow.Name,
                    result.Flow.Description,
                    result.Flow.UpdatedAt,
                    result.Flow.FolderId,
                    result.Flow.IsExample));

            return result.Success ? Ok(payload) : BadRequest(payload);
        }
        catch (HttpRequestException exception)
        {
            return Problem(
                title: "Failed to create flow in Langflow.",
                detail: exception.Message,
                statusCode: StatusCodes.Status502BadGateway);
        }
    }

    [HttpPost("flows/from-template")]
    public async Task<IActionResult> CreateFromTemplate([FromBody] CreateFlowFromTemplateInput input, CancellationToken cancellationToken)
    {
        try
        {
            var result = await Mediator.Send(
                new CloneAutomationFlowCommand(
                    input.TemplateFlowId,
                    input.Name,
                    input.Description),
                cancellationToken);

            var payload = new FlowOperationResult(
                result.Success,
                result.Message,
                result.Flow is null ? null : new FlowSummary(
                    result.Flow.Id,
                    result.Flow.Name,
                    result.Flow.Description,
                    result.Flow.UpdatedAt,
                    result.Flow.FolderId,
                    result.Flow.IsExample));

            return result.Success ? Ok(payload) : BadRequest(payload);
        }
        catch (HttpRequestException exception)
        {
            return Problem(
                title: "Failed to create flow from template.",
                detail: exception.Message,
                statusCode: StatusCodes.Status502BadGateway);
        }
    }

    [HttpPost("/api/jobs/daily/run-now")]
    public async Task<IActionResult> RunDailyJob(CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new QueueDailyMaintenanceJobCommand(), cancellationToken);
        return Ok(result);
    }

    private static string ResolveLangflowBrowserUrl(string? configuredBaseUrl)
    {
        if (string.IsNullOrWhiteSpace(configuredBaseUrl))
        {
            return string.Empty;
        }

        if (!Uri.TryCreate(configuredBaseUrl, UriKind.Absolute, out var uri))
        {
            return configuredBaseUrl;
        }

        if (string.Equals(uri.Host, "langflow", StringComparison.OrdinalIgnoreCase))
        {
            var builder = new UriBuilder(uri) { Host = "localhost" };
            return builder.Uri.ToString().TrimEnd('/');
        }

        return configuredBaseUrl.TrimEnd('/');
    }
}
