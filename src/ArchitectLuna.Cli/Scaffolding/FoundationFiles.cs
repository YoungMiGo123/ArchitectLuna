using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// Builds the production foundation every scaffolded solution ships with (see
/// docs/requirements/001-implementation-architecture.md): the Result pattern, user
/// context and date/time abstractions, correlation-ID + exception middleware, and the extension
/// methods (`AddApi`/`AddApplication`/`AddInfrastructure`/`UseApiMiddleware`/`MapApiEndpoints`/
/// `UseApiLogging`) that keep Program.cs small. Everything is a pure function from
/// <see cref="GenerationContext"/> (+ adapter/persistence choice) to <see cref="GeneratedFile"/>
/// records, so ArchitectLuna.Template.Tests can verify the full foundation without touching the
/// file system. Files are placed via the context's project targets, which is what makes one code
/// path serve both layouts: under vertical slice everything lands in the one Api project; under
/// Clean Architecture each file lands in the project that owns its concern.
/// </summary>
public static class FoundationFiles
{
    /// <summary>
    /// Every foundation file for one scaffolded solution. Scaffold-time only — `generate` never
    /// rewrites these. Persistence *registration* (AddPersistence, schema init, DB health check) is
    /// not here: the provider emits it from GenerateSolutionPersistence so it is regenerated with
    /// full entity knowledge; this only wires the stable `AddInfrastructure` that calls into it.
    /// </summary>
    public static IReadOnlyList<GeneratedFile> BuildAll(GenerationContext context, string adapterName, ApiStyle apiStyle = ApiStyle.MinimalApi)
    {
        var files = new List<GeneratedFile>
        {
            // Application-owned: Result pattern + abstractions the handlers depend on.
            new($"{context.Application.ProjectRoot}/Common/Results/Result.cs", BuildResult(context)),
            new($"{context.Application.ProjectRoot}/Common/Results/Error.cs", BuildError(context)),
            new($"{context.Application.ProjectRoot}/Common/Results/ValidationError.cs", BuildValidationError(context)),
            new($"{context.Application.ProjectRoot}/Common/Results/PagedResult.cs", BuildPagedResult(context)),
            new($"{context.Application.ProjectRoot}/Common/Abstractions/IDateTimeProvider.cs", BuildDateTimeProviderInterface(context)),
            new($"{context.Application.ProjectRoot}/Common/Abstractions/IUserContext.cs", BuildUserContextInterface(context)),
            new($"{context.Application.ProjectRoot}/ApplicationDependencyInjection.cs", BuildApplicationDependencyInjection(context, adapterName)),

            // Domain-owned: the base model every generated entity/document inherits.

            // Infrastructure-owned: technical implementations + persistence registration.
            new($"{context.Infrastructure.ProjectRoot}/Services/SystemDateTimeProvider.cs", BuildSystemDateTimeProvider(context)),
            new($"{context.Infrastructure.ProjectRoot}/InfrastructureDependencyInjection.cs", BuildInfrastructureDependencyInjection(context)),

            // Api-owned: HTTP concerns.
            new($"{context.Api.ProjectRoot}/Common/IEndpointDefinition.cs", BuildEndpointDefinitionInterface(context)),
            new($"{context.Api.ProjectRoot}/Common/ProblemDetailsExceptionHandler.cs", BuildProblemDetailsExceptionHandler(context)),
            new($"{context.Api.ProjectRoot}/Common/CorrelationIdMiddleware.cs", BuildCorrelationIdMiddleware(context)),
            new($"{context.Api.ProjectRoot}/Responses/ApiResponse.cs", BuildApiResponse(context)),
            new($"{context.Api.ProjectRoot}/Responses/ApiError.cs", BuildApiError(context)),
            new($"{context.Api.ProjectRoot}/Results/ResultExtensions.cs", BuildResultExtensions(context)),
            new($"{context.Api.ProjectRoot}/Responses/PagedResponse.cs", BuildPagedResponse(context)),
            new($"{context.Api.ProjectRoot}/Common/MiddlewareExtensions.cs", BuildMiddlewareExtensions(context)),
            new($"{context.Api.ProjectRoot}/Common/EndpointExtensions.cs", BuildEndpointExtensions(context, apiStyle)),
            new($"{context.Api.ProjectRoot}/Common/LoggingExtensions.cs", BuildLoggingExtensions(context)),
            new($"{context.Api.ProjectRoot}/Common/TelemetryExtensions.cs", BuildTelemetryExtensions(context)),
            new($"{context.Api.ProjectRoot}/Services/HttpUserContext.cs", BuildHttpUserContext(context)),
            new($"{context.Api.ProjectRoot}/ApiDependencyInjection.cs", BuildApiDependencyInjection(context, apiStyle)),
        };

        // Controllers style only: IActionResult-returning mirror of ResultExtensions. Not shipped
        // for Minimal API solutions — a solution has exactly one api-style, so the Minimal-API-only
        // ResultExtensions.cs above is the one always emitted, and this one only when needed.
        if (apiStyle == ApiStyle.Controllers)
        {
            files.Add(new($"{context.Api.ProjectRoot}/Results/ResultActionExtensions.cs", BuildResultActionExtensions(context)));
            files.Add(new($"{context.Api.ProjectRoot}/Common/KebabCaseRouteTransformer.cs", BuildKebabCaseRouteTransformer(context)));
        }

        // Mediator only: validation as a pipeline behavior registered once in AddApplication.
        // Wolverine gets the same from its FluentValidation middleware (UseFluentValidation in
        // Program.cs), so neither adapter's endpoints/controllers validate by hand.
        if (adapterName == "mediator")
        {
            files.Add(new($"{context.Application.ProjectRoot}/Common/Behaviors/ValidationBehavior.cs", BuildMediatorValidationBehavior(context)));
        }

        return files;
    }

    public static string BuildResult(GenerationContext context) =>
        $$"""
        namespace {{context.Application.RootNamespace}}.Common.Results;

        /// <summary>
        /// Explicit success/failure outcome for handlers — normal business outcomes (not found,
        /// conflict, validation failure) are values, not exceptions. The API layer translates a
        /// failed result to the matching HTTP status code.
        /// </summary>
        public class Result
        {
            protected Result(bool isSuccess, Error? error)
            {
                if (isSuccess && error is not null)
                {
                    throw new InvalidOperationException("A successful result cannot carry an error.");
                }

                if (!isSuccess && error is null)
                {
                    throw new InvalidOperationException("A failed result must carry an error.");
                }

                IsSuccess = isSuccess;
                Error = error;
            }

            public bool IsSuccess { get; }

            public bool IsFailure => !IsSuccess;

            public Error? Error { get; }

            public static Result Success() => new(true, null);

            public static Result Failure(Error error) => new(false, error);
        }

        public sealed class Result<T> : Result
        {
            private readonly T? _value;

            private Result(bool isSuccess, T? value, Error? error)
                : base(isSuccess, error)
            {
                _value = value;
            }

            /// <summary>The success value. Throws when accessed on a failed result — check <see cref="Result.IsSuccess"/> first.</summary>
            public T Value => IsSuccess
                ? _value!
                : throw new InvalidOperationException("Cannot access the value of a failed result.");

            public static Result<T> Success(T value) => new(true, value, null);

            public static new Result<T> Failure(Error error) => new(false, default, error);
        }
        """;

    public static string BuildError(GenerationContext context) =>
        $$"""
        namespace {{context.Application.RootNamespace}}.Common.Results;

        public enum ErrorType
        {
            Validation,
            NotFound,
            Conflict,
            Unauthorized,
            Forbidden,
            Unexpected,
        }

        public record Error(ErrorType Type, string Code, string Message)
        {
            public static Error Validation(string message) => new(ErrorType.Validation, "validation_failed", message);

            public static Error NotFound(string message) => new(ErrorType.NotFound, "not_found", message);

            public static Error Conflict(string message) => new(ErrorType.Conflict, "conflict", message);

            public static Error Unauthorized(string message) => new(ErrorType.Unauthorized, "unauthorized", message);

            public static Error Forbidden(string message) => new(ErrorType.Forbidden, "forbidden", message);

            public static Error Unexpected(string message) => new(ErrorType.Unexpected, "unexpected", message);
        }
        """;

    public static string BuildValidationError(GenerationContext context) =>
        $$"""
        namespace {{context.Application.RootNamespace}}.Common.Results;

        /// <summary>A validation failure carrying the per-field messages, for handler-level validation outcomes.</summary>
        public sealed record ValidationError : Error
        {
            public ValidationError(IReadOnlyDictionary<string, string[]> failures)
                : base(ErrorType.Validation, "validation_failed", "One or more validation failures occurred.")
            {
                Failures = failures;
            }

            public IReadOnlyDictionary<string, string[]> Failures { get; }
        }
        """;

    public static string BuildPagedResult(GenerationContext context) =>
        $$"""
        namespace {{context.Application.RootNamespace}}.Common.Results;

        public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, long TotalCount)
        {
            public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

            public bool HasNextPage => Page < TotalPages;

            public bool HasPreviousPage => Page > 1;
        }
        """;

    public static string BuildDateTimeProviderInterface(GenerationContext context) =>
        $$"""
        namespace {{context.Application.RootNamespace}}.Common.Abstractions;

        /// <summary>Injectable clock so application code never calls DateTime.UtcNow directly (testability).</summary>
        public interface IDateTimeProvider
        {
            DateTime UtcNow { get; }
        }
        """;

    public static string BuildUserContextInterface(GenerationContext context) =>
        $$"""
        namespace {{context.Application.RootNamespace}}.Common.Abstractions;

        /// <summary>
        /// Who is performing the current action. Application code depends on this abstraction —
        /// never on HttpContext directly; the API layer provides the HTTP-backed implementation.
        /// </summary>
        public interface IUserContext
        {
            string? UserId { get; }

            string? Email { get; }

            IReadOnlyList<string> Roles { get; }

            string? CorrelationId { get; }
        }
        """;

    public static string BuildApplicationDependencyInjection(GenerationContext context, string adapterName)
    {
        var registrations = adapterName switch
        {
            // Wolverine's handler discovery and its FluentValidation middleware are host-level
            // (UseWolverine in Program.cs), so only the validators register here. Mediator's
            // AddMediator is emitted by its source generator into this assembly (the one holding the
            // handlers); the source generator reads these options at compile time, so they must stay
            // literal. Scoped, not Mediator's Singleton default, because handlers take scoped
            // dependencies such as a DbContext. ValidationBehavior runs every message's validators
            // before its handler, so no endpoint validates by hand.
            "mediator" =>
                "        services.AddMediator((MediatorOptions options) =>\n" +
                "        {\n" +
                "            options.ServiceLifetime = ServiceLifetime.Scoped;\n" +
                "            options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];\n" +
                "        });\n" +
                "        services.AddValidatorsFromAssembly(typeof(ApplicationDependencyInjection).Assembly);",
            "wolverine" =>
                "        services.AddValidatorsFromAssembly(typeof(ApplicationDependencyInjection).Assembly);",
            _ => throw new InvalidOperationException($"Unknown adapter '{adapterName}'."),
        };

        var extraUsings = adapterName == "mediator"
            ? $"using Mediator;\nusing {context.Application.RootNamespace}.Common.Behaviors;\n"
            : string.Empty;

        return $$"""
        using FluentValidation;
        {{extraUsings}}using Microsoft.Extensions.DependencyInjection;

        namespace {{context.Application.RootNamespace}};

        /// <summary>
        /// Registers everything the Application layer owns: the dispatcher's handler discovery, its
        /// validation pipeline and the FluentValidation validators. This class is also the Application assembly's anchor
        /// type for assembly scanning.
        /// </summary>
        public static class ApplicationDependencyInjection
        {
            public static IServiceCollection AddApplication(this IServiceCollection services)
            {
        {{registrations}}
                return services;
            }
        }
        """;
    }

    public static string BuildSystemDateTimeProvider(GenerationContext context) =>
        $$"""
        using {{context.Application.RootNamespace}}.Common.Abstractions;

        namespace {{context.Infrastructure.RootNamespace}}.Services;

        public sealed class SystemDateTimeProvider : IDateTimeProvider
        {
            public DateTime UtcNow => DateTime.UtcNow;
        }
        """;

    public static string BuildInfrastructureDependencyInjection(GenerationContext context) =>
        $$"""
        using Microsoft.Extensions.Configuration;
        using Microsoft.Extensions.DependencyInjection;
        using {{context.Application.RootNamespace}}.Common.Abstractions;
        using {{context.Infrastructure.RootNamespace}}.Services;

        namespace {{context.Infrastructure.RootNamespace}};

        /// <summary>
        /// Registers the technical implementations this solution's Infrastructure owns: the
        /// date/time clock and — via the provider-generated <c>AddPersistence</c> extension (see
        /// PersistenceRegistration.cs, regenerated on every `generate`) — the persistence provider,
        /// its startup schema initialization, and its database health check.
        /// </summary>
        public static class InfrastructureDependencyInjection
        {
            public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
            {
                services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
                services.AddPersistence(configuration);
                return services;
            }
        }
        """;

    public static string BuildEndpointDefinitionInterface(GenerationContext context) =>
        $$"""
        namespace {{context.Api.RootNamespace}}.Common;

        /// <summary>
        /// Shared endpoint definition pattern: every generated endpoint implements this and is
        /// discovered/mapped by MapApiEndpoints(), so adding a feature never edits Program.cs.
        /// </summary>
        public interface IEndpointDefinition
        {
            void Map(IEndpointRouteBuilder app);
        }
        """;

    public static string BuildProblemDetailsExceptionHandler(GenerationContext context) =>
        $$"""
        using System.Data.Common;
        using FluentValidation;
        using Microsoft.AspNetCore.Diagnostics;
        using Microsoft.AspNetCore.Mvc;

        namespace {{context.Api.RootNamespace}}.Common;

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
        """;

    /// <summary>
    /// Mediator's validation pipeline step, registered once through
    /// <c>AddMediator(options.PipelineBehaviors)</c>: every message's FluentValidation validators run
    /// before its handler, and any failure throws ValidationException, which
    /// ProblemDetailsExceptionHandler returns as a 400 Problem Details response.
    /// </summary>
    public static string BuildMediatorValidationBehavior(GenerationContext context) =>
        $$"""
        using FluentValidation;
        using Mediator;

        namespace {{context.Application.RootNamespace}}.Common.Behaviors;

        /// <summary>Runs every FluentValidation validator for a message before its handler; throws ValidationException on failure.</summary>
        public sealed class ValidationBehavior<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse>
            where TMessage : notnull, IMessage
        {
            private readonly IEnumerable<IValidator<TMessage>> _validators;

            public ValidationBehavior(IEnumerable<IValidator<TMessage>> validators)
            {
                _validators = validators;
            }

            public async ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
            {
                var failures = new List<FluentValidation.Results.ValidationFailure>();
                foreach (var validator in _validators)
                {
                    var result = await validator.ValidateAsync(message, cancellationToken);
                    failures.AddRange(result.Errors);
                }

                if (failures.Count > 0)
                {
                    throw new ValidationException(failures);
                }

                return await next(message, cancellationToken);
            }
        }
        """;

    public static string BuildCorrelationIdMiddleware(GenerationContext context) =>
        $$"""
        using Serilog.Context;

        namespace {{context.Api.RootNamespace}}.Common;

        /// <summary>
        /// Accepts an incoming X-Correlation-ID header (or mints one), echoes it on the response,
        /// exposes it via HttpContext.Items for <c>IUserContext.CorrelationId</c>, and pushes it
        /// into the Serilog log context so every log line for the request carries it.
        /// </summary>
        public sealed class CorrelationIdMiddleware
        {
            public const string HeaderName = "X-Correlation-ID";

            private readonly RequestDelegate _next;

            public CorrelationIdMiddleware(RequestDelegate next)
            {
                _next = next;
            }

            public async Task InvokeAsync(HttpContext context)
            {
                var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var incoming) && !string.IsNullOrWhiteSpace(incoming)
                    ? incoming.ToString()
                    : Guid.NewGuid().ToString();

                context.Items[HeaderName] = correlationId;
                context.Response.Headers[HeaderName] = correlationId;

                using (LogContext.PushProperty("CorrelationId", correlationId))
                {
                    await _next(context);
                }
            }
        }
        """;

    /// <summary>
    /// The standard external response envelope (see docs/requirements/004-standards-return-types.md):
    /// every non-empty API response — Minimal API or Controller — wraps its body in this so a
    /// client never has to guess the shape. Internal <see cref="Result{T}"/> is never returned
    /// directly; <see cref="ResultExtensions"/> is the one place that translates one into the other.
    /// </summary>
    public static string BuildApiResponse(GenerationContext context) =>
        $$"""
        namespace {{context.Api.RootNamespace}}.Responses;

        public sealed record ApiResponse<T>(
            bool Success,
            T? Payload,
            ApiError? Error);

        public static class ApiResponse
        {
            public static ApiResponse<T> Success<T>(T payload) => new(true, payload, null);

            public static ApiResponse<T> Failure<T>(ApiError error) => new(false, default, error);
        }
        """;

    public static string BuildApiError(GenerationContext context) =>
        $$"""
        namespace {{context.Api.RootNamespace}}.Responses;

        public sealed record ApiError(
            string Code,
            string Message,
            string Type,
            IReadOnlyDictionary<string, string[]>? ValidationErrors = null);
        """;

    /// <summary>
    /// The one place a <see cref="Result"/> becomes an HTTP response, so every endpoint maps
    /// success/failure identically: success wraps the mapped payload in
    /// <c>ApiResponse&lt;T&gt;</c>; failure maps Validation→400, NotFound→404, Conflict→409,
    /// Unauthorized→401, Forbidden→403, Unexpected→500, all as <c>ApiResponse&lt;object?&gt;</c>.
    /// Generated endpoints call these instead of constructing response envelopes themselves.
    /// </summary>
    public static string BuildResultExtensions(GenerationContext context) =>
        $$"""
        using {{context.Application.RootNamespace}}.Common.Results;
        using {{context.Api.RootNamespace}}.Responses;

        namespace {{context.Api.RootNamespace}}.Results;

        public static class ResultExtensions
        {
            public static IResult ToOkResponse<TValue, TResponse>(this Result<TValue> result, Func<TValue, TResponse> map)
            {
                return result.IsSuccess
                    ? Microsoft.AspNetCore.Http.Results.Ok(ApiResponse.Success(map(result.Value)))
                    : result.ToErrorResponse();
            }

            public static IResult ToCreatedResponse<TValue, TResponse>(
                this Result<TValue> result,
                Func<TValue, string> location,
                Func<TValue, TResponse> map)
            {
                return result.IsSuccess
                    ? Microsoft.AspNetCore.Http.Results.Created(location(result.Value), ApiResponse.Success(map(result.Value)))
                    : result.ToErrorResponse();
            }

            public static IResult ToNoContentResponse<TValue>(this Result<TValue> result)
            {
                return result.IsSuccess
                    ? Microsoft.AspNetCore.Http.Results.NoContent()
                    : result.ToErrorResponse();
            }

            /// <summary>A failed Result as RFC 7807 Problem Details: ValidationError → 400 with per-field errors, the rest by error type.</summary>
            public static IResult ToErrorResponse(this Result result)
            {
                if (result.IsSuccess)
                {
                    throw new InvalidOperationException("Cannot convert a successful result to an error response.");
                }

                var error = result.Error!;
                var extensions = new Dictionary<string, object?> { ["code"] = error.Code };

                // Fully qualified: this class's own namespace has a sibling "Results" *namespace*
                // (the Result pattern types), which shadows ASP.NET's Results class here.
                return error is ValidationError validation
                    ? Microsoft.AspNetCore.Http.Results.ValidationProblem(
                        validation.Failures.ToDictionary(pair => pair.Key, pair => pair.Value),
                        detail: error.Message,
                        title: "One or more validation errors occurred.",
                        extensions: extensions)
                    : Microsoft.AspNetCore.Http.Results.Problem(
                        detail: error.Message,
                        statusCode: ToStatusCode(error.Type),
                        title: ToTitle(error.Type),
                        extensions: extensions);
            }

            private static int ToStatusCode(ErrorType type) => type switch
            {
                ErrorType.Validation => StatusCodes.Status400BadRequest,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
                ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
                ErrorType.Forbidden => StatusCodes.Status403Forbidden,
                _ => StatusCodes.Status500InternalServerError,
            };

            private static string ToTitle(ErrorType type) => type switch
            {
                ErrorType.Validation => "One or more validation errors occurred.",
                ErrorType.NotFound => "The resource was not found.",
                ErrorType.Conflict => "The request conflicts with the current state of the resource.",
                ErrorType.Unauthorized => "Authentication is required.",
                ErrorType.Forbidden => "Access to the resource is forbidden.",
                _ => "An unexpected error occurred.",
            };
        }
        """;

    /// <summary>
    /// The Controllers-style mirror of <see cref="BuildResultExtensions"/> — same success/failure
    /// mapping (200/201/204 on success; Validation→400, NotFound→404, Conflict→409,
    /// Unauthorized→401, Forbidden→403, Unexpected→500 on failure), but every method returns
    /// <see cref="Microsoft.AspNetCore.Mvc.IActionResult"/> instead of <see cref="IResult"/> so
    /// generated controller actions can return it directly. Only emitted for
    /// <see cref="ApiStyle.Controllers"/> solutions.
    /// </summary>
    public static string BuildResultActionExtensions(GenerationContext context) =>
        $$"""
        using Microsoft.AspNetCore.Mvc;
        using {{context.Application.RootNamespace}}.Common.Results;
        using {{context.Api.RootNamespace}}.Responses;

        namespace {{context.Api.RootNamespace}}.Results;

        public static class ResultActionExtensions
        {
            public static IActionResult ToOkActionResponse<TValue, TResponse>(this Result<TValue> result, Func<TValue, TResponse> map)
            {
                return result.IsSuccess
                    ? new OkObjectResult(ApiResponse.Success(map(result.Value)))
                    : result.ToErrorActionResponse();
            }

            public static IActionResult ToCreatedActionResponse<TValue, TResponse>(
                this Result<TValue> result,
                Func<TValue, string> location,
                Func<TValue, TResponse> map)
            {
                return result.IsSuccess
                    ? new CreatedResult(location(result.Value), ApiResponse.Success(map(result.Value)))
                    : result.ToErrorActionResponse();
            }

            public static IActionResult ToNoContentActionResponse<TValue>(this Result<TValue> result)
            {
                return result.IsSuccess
                    ? new NoContentResult()
                    : result.ToErrorActionResponse();
            }

            /// <summary>
            /// A failed Result as RFC 7807 Problem Details — the very same response the Minimal API
            /// style returns (ResultExtensions.ToErrorResponse), executed as an action result.
            /// </summary>
            public static IActionResult ToErrorActionResponse(this Result result) =>
                new HttpResultActionResult(result.ToErrorResponse());

            private sealed class HttpResultActionResult : IActionResult
            {
                private readonly IResult _result;

                public HttpResultActionResult(IResult result)
                {
                    _result = result;
                }

                public Task ExecuteResultAsync(ActionContext context) => _result.ExecuteAsync(context.HttpContext);
            }
        }
        """;

    /// <summary>
    /// Typed replacement for the anonymous paging object GetAll queries used to return — needed so
    /// OpenAPI can describe <c>ApiResponse&lt;PagedResponse&lt;T&gt;&gt;</c> instead of an anonymous
    /// shape. Mirrors <see cref="BuildPagedResult"/>'s computed properties.
    /// </summary>
    public static string BuildPagedResponse(GenerationContext context) =>
        $$"""
        namespace {{context.Api.RootNamespace}}.Responses;

        public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, long TotalCount)
        {
            public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

            public bool HasNextPage => Page < TotalPages;

            public bool HasPreviousPage => Page > 1;
        }
        """;

    public static string BuildMiddlewareExtensions(GenerationContext context) =>
        $$"""
        using Serilog;

        namespace {{context.Api.RootNamespace}}.Common;

        public static class MiddlewareExtensions
        {
            public static WebApplication UseApiMiddleware(this WebApplication app)
            {
                app.UseMiddleware<CorrelationIdMiddleware>();

                // Every error is RFC 7807 Problem Details: unhandled exceptions through
                // ProblemDetailsExceptionHandler, bare error status codes (404 for an unknown route,
                // 405, ...) through the status code pages.
                app.UseExceptionHandler();
                app.UseStatusCodePages();
                app.UseSerilogRequestLogging();

                if (app.Environment.IsDevelopment())
                {
                    app.UseSwagger();
                    app.UseSwaggerUI();
                }

                return app;
            }
        }
        """;

    public static string BuildEndpointExtensions(GenerationContext context, ApiStyle apiStyle = ApiStyle.MinimalApi)
    {
        // Controllers style: routing goes through ASP.NET's controller discovery
        // (MapControllers()), not the IEndpointDefinition reflection scan — a controllers-mode
        // solution has zero IEndpointDefinition types, so that scan would be a harmless no-op,
        // but gating it behind the style keeps the emitted code honest about what it actually uses.
        var mapEndpoints = apiStyle == ApiStyle.Controllers
            ? "        app.MapControllers();\n"
            : """
                    foreach (var endpointType in typeof(EndpointExtensions).Assembly.GetTypes()
                        .Where(t => typeof(IEndpointDefinition).IsAssignableFrom(t) && t is { IsAbstract: false, IsInterface: false }))
                    {
                        var endpoint = (IEndpointDefinition)Activator.CreateInstance(endpointType)!;
                        endpoint.Map(app);
                    }

            """;

        return $$"""
        using System.Text.Json;
        using Microsoft.AspNetCore.Diagnostics.HealthChecks;
        using Microsoft.Extensions.Diagnostics.HealthChecks;

        namespace {{context.Api.RootNamespace}}.Common;

        public static class EndpointExtensions
        {
            /// <summary>
            /// Maps the health probes plus every generated endpoint — adding a feature
            /// never edits Program.cs.
            /// <list type="bullet">
            ///   <item><c>/health/live</c> (liveness): the process is up and not deadlocked. Never
            ///   checks dependencies — a database outage must not make the platform restart every instance.</item>
            ///   <item><c>/health/ready</c> (readiness): dependencies tagged "ready" (the database)
            ///   are reachable, so the instance may receive traffic.</item>
            ///   <item><c>/health/startup</c> (startup): the same checks as readiness; holds off
            ///   liveness until the app has finished starting (e.g. schema initialisation).</item>
            ///   <item><c>/health</c>: alias of liveness (Docker HEALTHCHECK, older callers).</item>
            /// </list>
            /// Every probe answers 200/503 with a small JSON body listing each check.
            /// </summary>
            public static WebApplication MapApiEndpoints(this WebApplication app)
            {
                var live = new HealthCheckOptions { Predicate = check => check.Tags.Contains("live"), ResponseWriter = WriteHealthResponse };
                var ready = new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready"), ResponseWriter = WriteHealthResponse };
                app.MapHealthChecks("/health/live", live);
                app.MapHealthChecks("/health/ready", ready);
                app.MapHealthChecks("/health/startup", ready);
                app.MapHealthChecks("/health", live);

        {{mapEndpoints}}
                return app;
            }

            private static Task WriteHealthResponse(HttpContext context, HealthReport report)
            {
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsync(JsonSerializer.Serialize(new
                {
                    status = report.Status.ToString(),
                    totalDurationMs = report.TotalDuration.TotalMilliseconds,
                    checks = report.Entries.Select(entry => new
                    {
                        name = entry.Key,
                        status = entry.Value.Status.ToString(),
                        description = entry.Value.Description,
                        durationMs = entry.Value.Duration.TotalMilliseconds,
                    }),
                }));
            }
        }
        """;
    }

    /// <summary>
    /// Turns ASP.NET's <c>[controller]</c>/<c>[action]</c> route tokens into kebab case with the
    /// same word-splitting rule as <c>NamingConventions.ToKebabCase</c>, so a controller's
    /// <c>[Route("api/[controller]")]</c> expands to the exact route the generator infers.
    /// </summary>
    public static string BuildKebabCaseRouteTransformer(GenerationContext context) =>
        $$"""
        using System.Text.RegularExpressions;

        namespace {{context.Api.RootNamespace}}.Common;

        /// <summary>[controller] for LineItemsController becomes "line-items".</summary>
        public sealed partial class KebabCaseRouteTransformer : IOutboundParameterTransformer
        {
            public string? TransformOutbound(object? value)
            {
                if (value?.ToString() is not { Length: > 0 } text)
                {
                    return null;
                }

                var words = WordBoundary().Replace(text, " ").Split(new[] { ' ', '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
                return string.Join('-', words).ToLowerInvariant();
            }

            [GeneratedRegex(@"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
            private static partial Regex WordBoundary();
        }
        """;

    public static string BuildLoggingExtensions(GenerationContext context) =>
        $$"""
        using Serilog;

        namespace {{context.Api.RootNamespace}}.Common;

        public static class LoggingExtensions
        {
            /// <summary>
            /// Structured console logging via Serilog, configured from appsettings + DI-registered enrichers.
            /// writeToProviders also passes every event on to OpenTelemetry (see TelemetryExtensions).
            /// </summary>
            public static IHostBuilder UseApiLogging(this IHostBuilder host, IConfiguration configuration)
            {
                host.UseSerilog((context, services, loggerConfiguration) => loggerConfiguration
                    .ReadFrom.Configuration(context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext()
                    .WriteTo.Console(), writeToProviders: true);

                return host;
            }
        }
        """;

    public static string BuildTelemetryExtensions(GenerationContext context) =>
        $$"""
        using OpenTelemetry;
        using OpenTelemetry.Metrics;
        using OpenTelemetry.Trace;

        namespace {{context.Api.RootNamespace}}.Common;

        public static class TelemetryExtensions
        {
            /// <summary>
            /// OpenTelemetry logs, metrics and traces for incoming requests, outgoing HTTP calls and the
            /// .NET runtime. They are sent wherever the standard OTEL_EXPORTER_OTLP_ENDPOINT setting points
            /// (the Aspire AppHost sets it; so can any collector); without it nothing is exported.
            /// OTEL_SERVICE_NAME names the service.
            /// </summary>
            public static WebApplicationBuilder AddApiTelemetry(this WebApplicationBuilder builder)
            {
                // Serilog (UseApiLogging) writes the console; OpenTelemetry is the only other log provider.
                builder.Logging.ClearProviders();
                builder.Logging.AddOpenTelemetry(logging =>
                {
                    logging.IncludeFormattedMessage = true;
                    logging.IncludeScopes = true;
                });

                var telemetry = builder.Services.AddOpenTelemetry()
                    .WithMetrics(metrics => metrics
                        .AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddRuntimeInstrumentation())
                    .WithTracing(tracing => tracing
                        .AddSource(builder.Environment.ApplicationName)
                        // Health probes run every few seconds and would drown out real requests.
                        .AddAspNetCoreInstrumentation(options =>
                            options.Filter = context => !context.Request.Path.StartsWithSegments("/health"))
                        .AddHttpClientInstrumentation());

                if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
                {
                    telemetry.UseOtlpExporter();
                }

                return builder;
            }
        }
        """;

    public static string BuildHttpUserContext(GenerationContext context) =>
        $$"""
        using System.Diagnostics;
        using System.Security.Claims;
        using {{context.Api.RootNamespace}}.Common;
        using {{context.Application.RootNamespace}}.Common.Abstractions;

        namespace {{context.Api.RootNamespace}}.Services;

        /// <summary>HTTP-backed <see cref="IUserContext"/> — the Application layer only ever sees the abstraction.</summary>
        public sealed class HttpUserContext : IUserContext
        {
            private readonly IHttpContextAccessor _httpContextAccessor;

            public HttpUserContext(IHttpContextAccessor httpContextAccessor)
            {
                _httpContextAccessor = httpContextAccessor;
            }

            public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);

            public string? Email => User?.FindFirstValue(ClaimTypes.Email);

            public IReadOnlyList<string> Roles =>
                User?.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToList() ?? new List<string>();

            public string? CorrelationId =>
                _httpContextAccessor.HttpContext?.Items[CorrelationIdMiddleware.HeaderName] as string
            ?? Activity.Current?.TraceId.ToString();

            private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;
        }
        """;

    public static string BuildApiDependencyInjection(GenerationContext context, ApiStyle apiStyle = ApiStyle.MinimalApi)
    {
        // Controllers style needs MVC's controller services registered so generated
        // [ApiController] classes are discovered and their action results/model binding work;
        // Minimal API's IEndpointDefinition scan needs no framework registration at all.
        // The kebab-case token transformer makes [Route("api/[controller]")] on InvoicesController
        // resolve to /api/invoices (LineItemsController to /api/line-items), the same URLs the
        // Minimal API style maps.
        var controllerRegistration = apiStyle == ApiStyle.Controllers
            ? "        services.AddControllers(options =>\n" +
              "            options.Conventions.Add(new RouteTokenTransformerConvention(new KebabCaseRouteTransformer())));\n"
            : string.Empty;
        var controllerUsings = apiStyle == ApiStyle.Controllers
            ? "using Microsoft.AspNetCore.Mvc.ApplicationModels;\n"
            : string.Empty;

        return $$"""
        using System.Diagnostics;
        {{controllerUsings}}using {{context.Application.RootNamespace}}.Common.Abstractions;
        using {{context.Api.RootNamespace}}.Common;
        using Microsoft.Extensions.Diagnostics.HealthChecks;
        using {{context.Api.RootNamespace}}.Services;

        namespace {{context.Api.RootNamespace}};

        /// <summary>Registers the HTTP-facing services this Api project owns.</summary>
        public static class ApiDependencyInjection
        {
            public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
            {
        {{controllerRegistration}}
                // RFC 7807 Problem Details for every error response, each carrying the request's
                // trace and correlation IDs.
                services.AddProblemDetails(options => options.CustomizeProblemDetails = problem =>
                {
                    problem.ProblemDetails.Instance ??= $"{problem.HttpContext.Request.Method} {problem.HttpContext.Request.Path}";
                    problem.ProblemDetails.Extensions.TryAdd("traceId", Activity.Current?.Id ?? problem.HttpContext.TraceIdentifier);
                    if (problem.HttpContext.Items[CorrelationIdMiddleware.HeaderName] is string correlationId)
                    {
                        problem.ProblemDetails.Extensions.TryAdd("correlationId", correlationId);
                    }
                });
                services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

                services.AddEndpointsApiExplorer();
                services.AddSwaggerGen();
                // The liveness probe's only check: the process answers. Dependencies are "ready" checks.
                services.AddHealthChecks().AddCheck("self", () => HealthCheckResult.Healthy(), tags: new[] { "live" });

                // Retries, timeouts and a circuit breaker on every HttpClient made by IHttpClientFactory.
                services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler());

                services.AddHttpContextAccessor();
                services.AddScoped<IUserContext, HttpUserContext>();
                return services;
            }
        }
        """;
    }
}
