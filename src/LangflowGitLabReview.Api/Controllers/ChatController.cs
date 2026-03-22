using LangflowGitLabReview.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LangflowGitLabReview.Api.Controllers;

[Route("api/chat")]
public sealed class ChatController(LangflowClient langflowClient) : ApiControllerBase
{
    public sealed record ChatRequest(string Message, string SessionId, string FlowId);
    public sealed record ChatResponse(string Message);

    [HttpPost]
    public async Task<IActionResult> SendMessage([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message) || string.IsNullOrWhiteSpace(request.FlowId))
        {
            return BadRequest("Message and FlowId are required.");
        }

        try
        {
            var responseText = await langflowClient.RunReviewAsync(
                prompt: request.Message, 
                sessionId: request.SessionId ?? Guid.NewGuid().ToString(), 
                flowId: request.FlowId, 
                cancellationToken: cancellationToken);

            return Ok(new ChatResponse(responseText));
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
