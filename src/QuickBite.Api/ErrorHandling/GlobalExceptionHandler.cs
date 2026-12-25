using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using QuickBite.Domain.Common;

namespace QuickBite.Api.ErrorHandling;

/// <summary>
/// The single place exceptions become HTTP responses: domain exceptions map to 404 / 409 / 422,
/// everything else to 500. Controllers never catch exceptions (constitution IV).
/// </summary>
internal sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            BusinessRuleException => (StatusCodes.Status422UnprocessableEntity, "Business rule violated"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred"),
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            LogUnexpectedError(logger, exception, httpContext.Request.Method, httpContext.Request.Path);
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            // Never leak internal exception text for 500s.
            Detail = exception is DomainException ? exception.Message : null,
            Instance = httpContext.Request.Path,
        };

        if (exception is BusinessRuleException ruleException)
        {
            foreach (var (key, value) in ruleException.Details)
            {
                problem.Extensions[key] = value;
            }
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    [LoggerMessage(EventId = 5000, Level = LogLevel.Error, Message = "Unexpected error while handling {Method} {Path}")]
    private static partial void LogUnexpectedError(ILogger logger, Exception exception, string method, string path);
}
