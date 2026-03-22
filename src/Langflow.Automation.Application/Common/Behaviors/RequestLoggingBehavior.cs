using MediatR;
using Microsoft.Extensions.Logging;

namespace Langflow.Automation.Application.Common.Behaviors;

public sealed class RequestLoggingBehavior<TRequest, TResponse>(
    ILogger<RequestLoggingBehavior<TRequest, TResponse>> logger) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        logger.LogInformation("Handling CQRS request {RequestName}", requestName);

        try
        {
            var response = await next();
            logger.LogInformation("Handled CQRS request {RequestName}", requestName);
            return response;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "CQRS request {RequestName} failed", requestName);
            throw;
        }
    }
}
