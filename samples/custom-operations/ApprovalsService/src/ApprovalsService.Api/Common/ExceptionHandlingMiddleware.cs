using ApprovalsService.Api.Responses;
using FluentValidation;

namespace ApprovalsService.Api.Common;

/// <summary>
/// Last-resort translation of exceptions to the standard ApiResponse envelope (see
/// docs/requirements/004-standards-return-types.md) — every non-empty response, including
/// ones this middleware produces, must be wrapped, not just Result-pattern failures.
/// Normal business outcomes flow through the Result pattern, not exceptions — this
/// middleware covers hand-written code that throws: FluentValidation's ValidationException
/// becomes 400, KeyNotFoundException 404, UnauthorizedAccessException 403, a concurrency
/// conflict (matched by type name, not a hard EF Core reference — see below) becomes 409,
/// any other database update failure is logged and returned as a safe 500, and anything
/// else unhandled is logged and returned as a safe, generic 500.
///
/// EF Core's DbUpdateException/DbUpdateConcurrencyException are matched by
/// <c>ex.GetType().Name</c> instead of a `catch (DbUpdateException ex)` clause: the Api
/// project doesn't otherwise reference EF Core (that's an Infrastructure/Application
/// concern — see docs/ARCHITECTURE.md's layout section), and this middleware is the same
/// file for every persistence provider, so it can't special-case EF without either an
/// unwanted package reference or generating a second variant of this file.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException ex)
        {
            var failures = ex.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            await WriteResponse(context, StatusCodes.Status400BadRequest, new ApiError(
                "validation_failed", "One or more validation errors occurred.", "validation", failures));
        }
        catch (KeyNotFoundException ex)
        {
            await WriteResponse(context, StatusCodes.Status404NotFound, new ApiError("not_found", ex.Message, "not_found"));
        }
        catch (UnauthorizedAccessException ex)
        {
            await WriteResponse(context, StatusCodes.Status403Forbidden, new ApiError("forbidden", ex.Message, "forbidden"));
        }
        catch (Exception ex) when (ex.GetType().Name == "DbUpdateConcurrencyException")
        {
            await WriteResponse(context, StatusCodes.Status409Conflict, new ApiError(
                "conflict", "The record was modified or deleted by another process.", "conflict"));
        }
        catch (Exception ex) when (ex.GetType().Name == "DbUpdateException")
        {
            _logger.LogError(ex, "Database update failed for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteResponse(context, StatusCodes.Status500InternalServerError, new ApiError(
                "database_error", "A database error occurred.", "unexpected"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteResponse(context, StatusCodes.Status500InternalServerError, new ApiError(
                "unexpected", "An unexpected error occurred.", "unexpected"));
        }
    }

    private static Task WriteResponse(HttpContext context, int statusCode, ApiError error)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsJsonAsync(ApiResponse.Failure<object?>(error));
    }
}
