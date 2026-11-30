using EventManagement.Application.Common.Exceptions;
using EventManagement.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Middleware;

/// <summary>
/// One place that turns exceptions into clean JSON error responses with the right HTTP status,
/// so controllers stay free of try/catch and users never see stack traces.
/// </summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails problem;

        switch (exception)
        {
            case AppValidationException validation:
                problem = new ValidationProblemDetails(validation.Errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation failed"
                };
                break;
            case DomainException domain:
                problem = Create(StatusCodes.Status400BadRequest, "Request not allowed", domain.Message);
                break;
            case UnauthorizedException unauthorized:
                problem = Create(StatusCodes.Status401Unauthorized, "Unauthorized", unauthorized.Message);
                break;
            case ForbiddenException forbidden:
                problem = Create(StatusCodes.Status403Forbidden, "Forbidden", forbidden.Message);
                break;
            case NotFoundException notFound:
                problem = Create(StatusCodes.Status404NotFound, "Not found", notFound.Message);
                break;
            case ConflictException conflict:
                problem = Create(StatusCodes.Status409Conflict, "Conflict", conflict.Message);
                break;
            default:
                _logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                    httpContext.Request.Method, httpContext.Request.Path);
                problem = Create(StatusCodes.Status500InternalServerError, "Server error",
                    "An unexpected error occurred. Please try again later.");
                break;
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problem, problem.GetType(), cancellationToken);
        return true;
    }

    private static ProblemDetails Create(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };
}
