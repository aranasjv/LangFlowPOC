using LangflowGitLabReview.Api.Configuration;
using LangflowGitLabReview.Api.Models;
using LangflowGitLabReview.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

using Microsoft.AspNetCore.SignalR;
using LangflowGitLabReview.Api.Hubs;

namespace LangflowGitLabReview.Api.Controllers;

[Route("api/webhooks")]
public sealed class WebhooksController(
    ReviewQueue reviewQueue,
    ConfigurationDiagnostics diagnostics,
    IOptionsMonitor<GitLabOptions> gitLabOptions,
    IHubContext<AutomationHub> hubContext) : ApiControllerBase
{
    [HttpPost("gitlab")]
    public async Task<IActionResult> ReceiveGitLabWebhook(
        [FromBody] GitLabPushEvent payload,
        CancellationToken cancellationToken)
    {
        var missing = diagnostics.GetMissingCriticalSettings();
        if (missing.Count > 0)
        {
            return Problem(
                title: "Review pipeline is not configured.",
                detail: "Set the missing configuration values before accepting GitLab webhooks.",
                statusCode: StatusCodes.Status503ServiceUnavailable,
                extensions: new Dictionary<string, object?> { ["missingConfiguration"] = missing });
        }

        if (!GitLabWebhookValidator.IsValidSecret(Request.Headers["X-Gitlab-Token"], gitLabOptions.CurrentValue.WebhookSecret))
        {
            return Problem(
                title: "Unauthorized webhook.",
                detail: "The X-Gitlab-Token header did not match the configured webhook secret.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var eventName = Request.Headers["X-Gitlab-Event"].ToString();
        if (!GitLabWebhookValidator.IsPushEvent(eventName, payload))
        {
            return Ok(new
            {
                status = "ignored",
                reason = "Only GitLab push events are handled by this PoC.",
                eventName
            });
        }

        await reviewQueue.EnqueueAsync(
            new GitLabWebhookEnvelope(
                payload,
                eventName,
                Request.Headers["X-Gitlab-Event-UUID"].ToString(),
                Request.Headers["X-Gitlab-Webhook-UUID"].ToString()),
            cancellationToken);

        var commitsReceived = payload.Commits?.Count ?? 0;
        var commitsQueued = commitsReceived == 0
            ? 1
            : Math.Min(commitsReceived, diagnostics.CurrentReviewOptions.MaxCommitsPerPush);

        var payloadResponse = new
        {
            status = "accepted",
            eventName,
            commitsReceived,
            commitsQueued
        };

        await hubContext.Clients.All.SendAsync("WebhookReceived", payloadResponse, cancellationToken);

        return Accepted(payloadResponse);
    }
}
