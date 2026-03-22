using LangflowGitLabReview.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LangflowGitLabReview.Api.Controllers;

[Route("api/audit")]
public sealed class AuditController(ReviewAuditDbContext dbContext) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAudits([FromQuery] int limit = 50, CancellationToken cancellationToken = default)
    {
        var audits = await dbContext.Audits
            .OrderByDescending(a => a.Timestamp)
            .Take(limit)
            .ToListAsync(cancellationToken);
            
        return Ok(audits);
    }
}
