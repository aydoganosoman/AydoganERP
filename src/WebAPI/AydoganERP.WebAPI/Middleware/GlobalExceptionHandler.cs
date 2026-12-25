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
                Title = "Bir veya daha fazla doğrulama hatası var."
            },
            BadHttpRequestException badRequest => new ProblemDetails { Status = badRequest.StatusCode, Title = "İstek geçersiz." },
            ForbiddenAccessException => new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "Erişim yasak." },
            // Domain messages are written by us for callers, so they are safe to return.
            DomainException domain => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "İstek bir iş kuralına aykırı.",
                Detail = domain.Message
            },
            // The integrator's own reason, so the user can correct the document or the account.
            IntegratorRejectedException rejected => new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "E-belge entegratörü isteği reddetti.",
                Detail = rejected.Message
            },
            IntegratorUnavailableException => new ProblemDetails
            {
                Status = StatusCodes.Status502BadGateway,
                Title = "E-belge entegratörüne şu an ulaşılamıyor. Daha sonra tekrar deneyin."
            },
            NotFoundException => new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Kayıt bulunamadı." },
            KeyNotFoundException => new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Kayıt bulunamadı." },
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Kayıt zaten var." },
            _ => new ProblemDetails { Status = StatusCodes.Status500InternalServerError, Title = "Beklenmeyen bir hata oluştu." }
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
