using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LangflowGitLabReview.Api.Infrastructure;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    grouping => grouping.Key,
                    grouping => grouping.Select(error => error.ErrorMessage).ToArray());

            var validationProblem = new ValidationProblemDetails(errors)
            {
                Title = "Validation failed.",
                Status = StatusCodes.Status400BadRequest
            };

            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(validationProblem, cancellationToken);
            return true;
        }

        if (exception is HttpRequestException httpRequestException)
        {
            logger.LogWarning(httpRequestException, "Downstream HTTP request failed.");

            var details = new ProblemDetails
            {
                Title = "External service call failed.",
                Detail = httpRequestException.Message,
                Status = StatusCodes.Status502BadGateway
            };

            httpContext.Response.StatusCode = StatusCodes.Status502BadGateway;
            await httpContext.Response.WriteAsJsonAsync(details, cancellationToken);
            return true;
        }

        return false;
    }
}
