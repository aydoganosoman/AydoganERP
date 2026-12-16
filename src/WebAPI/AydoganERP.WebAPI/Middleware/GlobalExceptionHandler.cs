using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Common;
using EInvoice.Abstractions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AydoganERP.WebAPI.Middleware;

/// <summary>Maps exceptions to problem details without exposing internal messages.</summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails problem = exception switch
        {
            ValidationException validation => new ValidationProblemDetails(validation.Errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred."
            },
            BadHttpRequestException badRequest => new ProblemDetails { Status = badRequest.StatusCode, Title = "The request is invalid." },
            ForbiddenAccessException => new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "Access is forbidden." },
            // Domain messages are written by us for callers, so they are safe to return.
            DomainException domain => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "The request breaks a business rule.",
                Detail = domain.Message
            },
            // The integrator's own reason, so the user can correct the document or the account.
            IntegratorRejectedException rejected => new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "The e-document integrator refused the request.",
                Detail = rejected.Message
            },
            IntegratorUnavailableException => new ProblemDetails
            {
                Status = StatusCodes.Status502BadGateway,
                Title = "The e-document integrator is not available. Try again later."
            },
            NotFoundException => new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "The resource was not found." },
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "The record already exists." },
            _ => new ProblemDetails { Status = StatusCodes.Status500InternalServerError, Title = "An unexpected error occurred." }
        };

        if (problem.Status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
        }

        context.Response.StatusCode = problem.Status!.Value;
        await context.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, "application/problem+json", cancellationToken);
        return true;
    }
}
