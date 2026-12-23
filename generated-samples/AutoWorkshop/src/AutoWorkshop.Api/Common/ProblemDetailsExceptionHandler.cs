using System.Data.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AutoWorkshop.Api.Common;

/// <summary>
/// Turns every unhandled exception into an RFC 7807 Problem Details response, through the
/// registered <see cref="IProblemDetailsService"/> (AddProblemDetails), so exceptions,
/// Result failures and framework errors all share one error shape.
///
/// The validation pipeline (Mediator's ValidationBehavior / Wolverine's FluentValidation
/// middleware) throws FluentValidation's ValidationException before a handler runs; it becomes
/// a 400 with the per-field <c>errors</c>. A bad request the framework rejects (unreadable
/// JSON, a route or query value of the wrong type) becomes 400, KeyNotFoundException 404,
/// UnauthorizedAccessException 403, a concurrency conflict or a broken database constraint 409
/// (the constraint's name goes to the log, never to the client), and anything else is logged
/// and returned as a safe 500 with no exception details.
///
/// EF Core's DbUpdateException/DbUpdateConcurrencyException are matched by type name, so the
/// Api project needs no EF Core reference and this file is the same for every persistence
/// provider.
/// </summary>
public sealed class ProblemDetailsExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<ProblemDetailsExceptionHandler> _logger;

    public ProblemDetailsExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<ProblemDetailsExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ValidationException validation => new HttpValidationProblemDetails(validation.Errors
                .GroupBy(failure => failure.PropertyName)
                .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray()))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
            },
            BadHttpRequestException badRequest => new ProblemDetails
            {
                Status = badRequest.StatusCode,
                Title = "The request is invalid.",
                Detail = badRequest.Message,
            },
            KeyNotFoundException notFound => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "The resource was not found.",
                Detail = notFound.Message,
            },
            UnauthorizedAccessException forbidden => new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Access to the resource is forbidden.",
                Detail = forbidden.Message,
            },
            _ when exception.GetType().Name == "DbUpdateConcurrencyException" => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The record was modified or deleted by another process.",
            },
            _ when IsConstraintViolation(exception) => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The request conflicts with the current state of the resource.",
                Detail = "It breaks a rule about data that is already stored, such as a value that must be unique.",
                Extensions = { ["code"] = "conflict" },
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = exception.GetType().Name == "DbUpdateException"
                    ? "A database error occurred."
                    : "An unexpected error occurred.",
            },
        };

        if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else if (IsConstraintViolation(exception))
        {
            _logger.LogWarning(exception, "Database constraint broken by {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;

        // The exception handler clears response headers before this runs; keep the echo.
        if (httpContext.Items[CorrelationIdMiddleware.HeaderName] is string correlationId)
        {
            httpContext.Response.Headers[CorrelationIdMiddleware.HeaderName] = correlationId;
        }

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    /// <summary>
    /// True when the database refused a write because of a unique, foreign key, check or exclusion
    /// constraint: PostgreSQL by SQLSTATE, SQL Server by error number.
    /// </summary>
    private static bool IsConstraintViolation(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbException database
                && (database.SqlState is "23001" or "23503" or "23505" or "23514" or "23P01"
                    || database.GetType().GetProperty("Number")?.GetValue(database) is 547 or 2601 or 2627))
            {
                return true;
            }
        }

        return false;
    }
}
