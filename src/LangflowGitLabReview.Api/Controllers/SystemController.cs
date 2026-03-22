using LangflowGitLabReview.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LangflowGitLabReview.Api.Controllers;

[Route("api")]
public sealed class SystemController(ConfigurationDiagnostics diagnostics) : ApiControllerBase
{
    [HttpGet]
    public IActionResult GetApiInfo() => Ok(new
    {
        service = "langflow-gitlab-review-poc",
        runtime = ".NET 10",
        status = "ok"
    });

    [HttpGet("health")]
    public IActionResult GetHealth()
    {
        var missing = diagnostics.GetMissingCriticalSettings();
        return Ok(new
        {
            status = missing.Count == 0 ? "ok" : "degraded",
            missingConfiguration = missing
        });
    }
}
