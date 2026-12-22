using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.VerticalSlice;

/// <summary>
/// docs/requirements/002-testing-layer.md §Production Foundation Tests, vertical-slice profile:
/// every scaffold ships the Result pattern, BaseEntity, middleware, user-context/date-time
/// abstractions, and DI/endpoint extension methods — and Program.cs keeps the clean extension
/// style instead of accumulating raw registrations.
/// </summary>
public sealed class ProductionFoundationTests
{
    private const string Api = "src/BillingService.Api";

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Foundation_ContainsEveryRequiredFile(string adapter)
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), adapter);
        var paths = files.Select(f => f.RelativePath).ToHashSet();

        var expected = new[]
        {
            $"{Api}/Common/Results/Result.cs",
            $"{Api}/Common/Results/Error.cs",
            $"{Api}/Common/Results/ValidationError.cs",
            $"{Api}/Common/Results/PagedResult.cs",
            $"{Api}/Common/Abstractions/IDateTimeProvider.cs",
            $"{Api}/Common/Abstractions/IUserContext.cs",
            $"{Api}/Persistence/Common/BaseEntity.cs",
            $"{Api}/Persistence/Services/SystemDateTimeProvider.cs",
            $"{Api}/Common/IEndpointDefinition.cs",
            $"{Api}/Common/ProblemDetailsExceptionHandler.cs",
            $"{Api}/Common/CorrelationIdMiddleware.cs",
            $"{Api}/Responses/ApiResponse.cs",
            $"{Api}/Responses/ApiError.cs",
            $"{Api}/Results/ResultExtensions.cs",
            $"{Api}/Responses/PagedResponse.cs",
            $"{Api}/Common/MiddlewareExtensions.cs",
            $"{Api}/Common/EndpointExtensions.cs",
            $"{Api}/Common/LoggingExtensions.cs",
            $"{Api}/Services/HttpUserContext.cs",
            $"{Api}/ApiDependencyInjection.cs",
            $"{Api}/ApplicationDependencyInjection.cs",
            $"{Api}/Persistence/InfrastructureDependencyInjection.cs",
        };

        Assert.All(expected, path => Assert.Contains(path, paths));
    }

    [Fact]
    public void ResultPattern_DeclaresAllRequiredTypes()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");

        var result = GenerationTestHarness.ContentOf(files, $"{Api}/Common/Results/Result.cs");
        Assert.Contains("public class Result", result);
        Assert.Contains("public sealed class Result<T> : Result", result);

        var error = GenerationTestHarness.ContentOf(files, $"{Api}/Common/Results/Error.cs");
        Assert.Contains("public enum ErrorType", error);
        Assert.Contains("public record Error(ErrorType Type, string Code, string Message)", error);

        Assert.Contains("public sealed record ValidationError : Error", GenerationTestHarness.ContentOf(files, $"{Api}/Common/Results/ValidationError.cs"));
        Assert.Contains("public sealed record PagedResult<T>", GenerationTestHarness.ContentOf(files, $"{Api}/Common/Results/PagedResult.cs"));
    }

    [Fact]
    public void ResultExtensions_MapEveryErrorTypeToItsStatusCode()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");
        var content = GenerationTestHarness.ContentOf(files, $"{Api}/Results/ResultExtensions.cs");

        Assert.Contains("ErrorType.Validation => StatusCodes.Status400BadRequest", content);
        Assert.Contains("ErrorType.NotFound => StatusCodes.Status404NotFound", content);
        Assert.Contains("ErrorType.Conflict => StatusCodes.Status409Conflict", content);
        Assert.Contains("ErrorType.Unauthorized => StatusCodes.Status401Unauthorized", content);
        Assert.Contains("ErrorType.Forbidden => StatusCodes.Status403Forbidden", content);
        Assert.Contains("StatusCodes.Status500InternalServerError", content);
    }

    [Fact]
    public void ApiResponse_WrapsSuccessAndFailurePayloads()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");

        var response = GenerationTestHarness.ContentOf(files, $"{Api}/Responses/ApiResponse.cs");
        Assert.Contains("public sealed record ApiResponse<T>(", response);
        Assert.Contains("bool Success", response);
        Assert.Contains("T? Payload", response);
        Assert.Contains("ApiError? Error", response);

        var error = GenerationTestHarness.ContentOf(files, $"{Api}/Responses/ApiError.cs");
        Assert.Contains("public sealed record ApiError(", error);
        Assert.Contains("string Code", error);
        Assert.Contains("string Message", error);
        Assert.Contains("string Type", error);
        Assert.Contains("IReadOnlyDictionary<string, string[]>? ValidationErrors", error);
    }

    [Fact]
    public void ResultExtensions_CentralizesResultToResponseMapping()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");
        var content = GenerationTestHarness.ContentOf(files, $"{Api}/Results/ResultExtensions.cs");

        Assert.Contains("public static IResult ToOkResponse<TValue, TResponse>", content);
        Assert.Contains("public static IResult ToCreatedResponse<TValue, TResponse>", content);
        Assert.Contains("public static IResult ToNoContentResponse<TValue>", content);
        Assert.Contains("public static IResult ToErrorResponse(this Result result)", content);
        Assert.Contains("ApiResponse.Success(map(result.Value))", content);

        // Failures are RFC 7807 Problem Details, never the success envelope.
        Assert.Contains("Microsoft.AspNetCore.Http.Results.ValidationProblem(", content);
        Assert.Contains("Microsoft.AspNetCore.Http.Results.Problem(", content);
        Assert.DoesNotContain("ApiResponse.Failure", content);
        Assert.DoesNotContain("ToValidationErrorResponse", content);
    }

    [Fact]
    public void ExceptionHandler_ReturnsProblemDetailsForUnhandledFailures()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");
        var content = GenerationTestHarness.ContentOf(files, $"{Api}/Common/ProblemDetailsExceptionHandler.cs");

        Assert.Contains("public sealed class ProblemDetailsExceptionHandler : IExceptionHandler", content);
        Assert.Contains("_problemDetailsService.TryWriteAsync(", content);
        Assert.Contains("ValidationException validation => new HttpValidationProblemDetails(", content);
        Assert.DoesNotContain("ApiResponse.Failure", content);
    }

    [Fact]
    public void BaseEntity_CarriesProductionAuditFields()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");
        var content = GenerationTestHarness.ContentOf(files, $"{Api}/Persistence/Common/BaseEntity.cs");

        Assert.Contains("public abstract class BaseEntity", content);
        foreach (var member in new[] { "Guid Id", "DateTime CreatedAt", "string? CreatedBy", "DateTime? UpdatedAt", "string? UpdatedBy", "bool IsDeleted" })
        {
            Assert.Contains(member, content);
        }
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void ProgramCs_KeepsTheCleanExtensionShape(string adapter)
    {
        var program = ProgramCsBuilder.BuildProgramCs(GenerationTestHarness.VerticalSliceContext(), adapter);

        Assert.Contains("builder.Host.UseApiLogging(builder.Configuration);", program);
        Assert.Contains(".AddApi(builder.Configuration)", program);
        Assert.Contains(".AddApplication()", program);
        Assert.Contains(".AddInfrastructure(builder.Configuration);", program);
        Assert.Contains("app.UseApiMiddleware();", program);
        Assert.Contains("app.MapApiEndpoints();", program);

        // Program.cs must not be a dumping ground — the low-level registrations live behind
        // the extension methods.
        Assert.DoesNotContain("AddSwaggerGen", program);
        Assert.DoesNotContain("AddHealthChecks", program);
        Assert.DoesNotContain("UseSerilog(", program);
        Assert.DoesNotContain("AddMediator", program);
        Assert.DoesNotContain("AddValidatorsFromAssembly", program);
    }

    [Fact]
    public void ProgramCs_Wolverine_BootstrapsDispatcherWithRuntimeCompilation()
    {
        var program = ProgramCsBuilder.BuildProgramCs(GenerationTestHarness.VerticalSliceContext(), "wolverine");

        Assert.Contains("builder.Host.UseWolverine(", program);
        Assert.Contains("opts.UseRuntimeCompilation();", program);
    }

    [Fact]
    public void ProgramCs_Wolverine_CompilesHandlersAtStartupOutsideDevelopment()
    {
        var program = ProgramCsBuilder.BuildProgramCs(GenerationTestHarness.VerticalSliceContext(), "wolverine");

        // Wolverine 7's Production default (Static, pre-generated code only) can't start a
        // generated solution; only the Production profile is changed, Development stays as is.
        Assert.Contains("builder.Services.CritterStackDefaults(critter => critter.Production.GeneratedCodeMode = TypeLoadMode.Dynamic);", program);
        Assert.Contains("using JasperFx.CodeGeneration;", program);
        Assert.DoesNotContain("Development.GeneratedCodeMode", program);
        Assert.DoesNotContain("RestoreV6Defaults", program);
    }

    [Fact]
    public void ProgramCs_Mediator_HasNoWolverineCodeGenerationSettings()
    {
        var program = ProgramCsBuilder.BuildProgramCs(GenerationTestHarness.VerticalSliceContext(), "mediator");

        Assert.DoesNotContain("CritterStackDefaults", program);
        Assert.DoesNotContain("JasperFx", program);
    }

    [Fact]
    public void Middleware_IsRegisteredThroughExtensionMethods()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");
        var middleware = GenerationTestHarness.ContentOf(files, $"{Api}/Common/MiddlewareExtensions.cs");

        Assert.Contains("UseMiddleware<CorrelationIdMiddleware>", middleware);
        Assert.Contains("app.UseExceptionHandler();", middleware);
        Assert.Contains("app.UseStatusCodePages();", middleware);
        Assert.DoesNotContain("ExceptionHandlingMiddleware", middleware);
        Assert.Contains("UseSerilogRequestLogging", middleware);

        var endpoints = GenerationTestHarness.ContentOf(files, $"{Api}/Common/EndpointExtensions.cs");
        Assert.Contains("MapHealthChecks(\"/health\"", endpoints);
        Assert.Contains("MapHealthChecks(\"/health/ready\"", endpoints);
        Assert.Contains("IEndpointDefinition", endpoints);
    }

    [Fact]
    public void ExceptionHandler_HandlesDbUpdateConcurrencyAsConflictAndDbUpdateAsLoggedFailure()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");
        var handler = GenerationTestHarness.ContentOf(files, $"{Api}/Common/ProblemDetailsExceptionHandler.cs");

        Assert.Contains("DbUpdateConcurrencyException", handler);
        Assert.Contains("StatusCodes.Status409Conflict", handler);
        Assert.Contains("DbUpdateException", handler);
        Assert.Contains("A database error occurred.", handler);
        Assert.Contains("_logger.LogError(", handler);
    }

    [Theory]
    [InlineData(ApiStyle.MinimalApi)]
    [InlineData(ApiStyle.Controllers)]
    public void AddApi_RegistersProblemDetailsAndTheExceptionHandler(ApiStyle apiStyle)
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator", apiStyle);
        var content = GenerationTestHarness.ContentOf(files, $"{Api}/ApiDependencyInjection.cs");

        Assert.Contains("services.AddProblemDetails(", content);
        Assert.Contains("services.AddExceptionHandler<ProblemDetailsExceptionHandler>();", content);
        Assert.Contains("\"traceId\"", content);
        Assert.Contains("\"correlationId\"", content);
    }

    [Fact]
    public void Mediator_RunsValidationAsAPipelineBehaviorRegisteredOnce()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");

        var behavior = GenerationTestHarness.ContentOf(files, $"{Api}/Common/Behaviors/ValidationBehavior.cs");
        Assert.Contains("public sealed class ValidationBehavior<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse>", behavior);
        Assert.Contains("throw new ValidationException(failures);", behavior);

        var application = GenerationTestHarness.ContentOf(files, $"{Api}/ApplicationDependencyInjection.cs");
        Assert.Contains("options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];", application);
    }

    [Fact]
    public void Wolverine_RunsValidationAsMiddleware_AndShipsNoMediatorBehavior()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "wolverine");
        Assert.DoesNotContain(files, f => f.RelativePath.EndsWith("ValidationBehavior.cs", StringComparison.Ordinal));

        var program = ProgramCsBuilder.BuildProgramCs(GenerationTestHarness.VerticalSliceContext(), "wolverine");
        Assert.Contains("using Wolverine.FluentValidation;", program);
        Assert.Contains("opts.UseFluentValidation(RegistrationBehavior.ExplicitRegistration);", program);
    }

    [Theory]
    [InlineData("mediator", "AddMediator", true)]
    [InlineData("mediator", "AddValidatorsFromAssembly", true)]
    [InlineData("wolverine", "AddValidatorsFromAssembly", true)]
    [InlineData("wolverine", "AddMediator", false)]
    public void AddApplication_RegistersTheChosenDispatchersServices(string adapter, string registration, bool expected)
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), adapter);
        var content = GenerationTestHarness.ContentOf(files, $"{Api}/ApplicationDependencyInjection.cs");

        Assert.Equal(expected, content.Contains(registration));
    }

    [Fact]
    public void AddInfrastructure_RegistersTheClockAndDelegatesToAddPersistence()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");
        var content = GenerationTestHarness.ContentOf(files, $"{Api}/Persistence/InfrastructureDependencyInjection.cs");

        Assert.Contains("services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();", content);
        Assert.Contains("services.AddPersistence(configuration);", content);
    }

    [Theory]
    [InlineData("in-memory", "services.AddSingleton<InMemoryStore>();")]
    [InlineData("efcore-postgres", "options.UseNpgsql(configuration.GetConnectionString(\"Default\")")]
    [InlineData("efcore-sqlserver", "options.UseSqlServer(configuration.GetConnectionString(\"Default\")")]
    [InlineData("marten", "options.Connection(configuration.GetConnectionString(\"Default\")!)")]
    public void AddPersistence_RegistersTheChosenPersistenceProvider(string persistence, string expectedRegistration)
    {
        var files = GenerationTestHarness.PersistenceSolutionFiles(GenerationTestHarness.VerticalSliceContext(), persistence, GenerationTestHarness.InvoiceFeature());
        var content = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Persistence/PersistenceRegistration.cs");

        Assert.Contains("public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)", content);
        Assert.Contains(expectedRegistration, content);
    }

    [Theory]
    [InlineData("efcore-postgres")]
    [InlineData("efcore-sqlserver")]
    public void EfCore_AddPersistence_CreatesSchemaAtStartupAndAddsAReadinessHealthCheck(string persistence)
    {
        var context = GenerationTestHarness.VerticalSliceContext();
        var files = GenerationTestHarness.PersistenceSolutionFiles(context, persistence, GenerationTestHarness.InvoiceFeature());

        var registration = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Persistence/PersistenceRegistration.cs");
        Assert.Contains("services.AddHostedService<DatabaseInitializer>();", registration);
        Assert.Contains("AddCheck<DatabaseHealthCheck>(\"database\", tags: new[] { \"ready\" })", registration);
        Assert.Contains("EnableRetryOnFailure()", registration);

        var initializer = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Persistence/DatabaseInitializer.cs");
        Assert.Contains("MigrateAsync", initializer);
        Assert.Contains("CreateTablesAsync", initializer); // not EnsureCreated: it skips a database Wolverine already put tables in

        var health = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Persistence/DatabaseHealthCheck.cs");
        Assert.Contains("CanConnectAsync", health);
    }

    [Fact]
    public void Marten_AddPersistence_RegistersDocumentsAndAppliesSchemaAtStartup()
    {
        var context = GenerationTestHarness.VerticalSliceContext();
        var files = GenerationTestHarness.PersistenceSolutionFiles(context, "marten", GenerationTestHarness.InvoiceFeature());

        var registration = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Persistence/PersistenceRegistration.cs");
        Assert.Contains("options.RegisterDocumentType<Invoice>();", registration);
        Assert.Contains("ApplyAllDatabaseChangesOnStartup()", registration);
        Assert.Contains("AddCheck<MartenHealthCheck>(\"database\", tags: new[] { \"ready\" })", registration);
    }

    [Fact]
    public void None_AddPersistence_IsANoOp()
    {
        var files = GenerationTestHarness.PersistenceSolutionFiles(GenerationTestHarness.VerticalSliceContext(), "none", GenerationTestHarness.InvoiceFeature());
        var content = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Persistence/PersistenceRegistration.cs");

        Assert.Contains("public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration) => services;", content);
        Assert.DoesNotContain("AddDbContext", content);
        Assert.DoesNotContain("AddMarten", content);
    }

    [Fact]
    public void UserContext_ApplicationSeesAbstraction_ApiOwnsImplementation()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");

        var abstraction = GenerationTestHarness.ContentOf(files, $"{Api}/Common/Abstractions/IUserContext.cs");
        Assert.DoesNotContain("IHttpContextAccessor", abstraction);
        Assert.DoesNotContain("using Microsoft.AspNetCore", abstraction);

        var implementation = GenerationTestHarness.ContentOf(files, $"{Api}/Services/HttpUserContext.cs");
        Assert.Contains("IHttpContextAccessor", implementation);
        Assert.Contains(": IUserContext", implementation);

        var registration = GenerationTestHarness.ContentOf(files, $"{Api}/ApiDependencyInjection.cs");
        Assert.Contains("services.AddScoped<IUserContext, HttpUserContext>();", registration);
    }

    [Fact]
    public void OnStartupApplyMode_EfCore_RegistersDatabaseInitializerHostedService()
    {
        var context = GenerationTestHarness.VerticalSliceContext();
        var files = GenerationTestHarness.PersistenceSolutionFiles(context, "efcore-postgres", GenerationTestHarness.InvoiceFeature(), DatabaseApplyMode.OnStartup);
        var registration = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Persistence/PersistenceRegistration.cs");

        Assert.Contains("services.AddHostedService<DatabaseInitializer>();", registration);
    }

    [Theory]
    [InlineData(DatabaseApplyMode.Manual)]
    [InlineData(DatabaseApplyMode.OnGenerate)]
    public void NonStartupApplyMode_EfCore_DoesNotRegisterDatabaseInitializerHostedService(DatabaseApplyMode applyMode)
    {
        var context = GenerationTestHarness.VerticalSliceContext();
        var files = GenerationTestHarness.PersistenceSolutionFiles(context, "efcore-postgres", GenerationTestHarness.InvoiceFeature(), applyMode);
        var registration = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Persistence/PersistenceRegistration.cs");

        Assert.DoesNotContain("services.AddHostedService<DatabaseInitializer>();", registration);
        // Readiness reporting is independent of apply mode.
        Assert.Contains("AddCheck<DatabaseHealthCheck>(\"database\", tags: new[] { \"ready\" })", registration);
    }

    [Fact]
    public void OnStartupApplyMode_MartenSetsAutoCreateSchemaObjectsToAllAndAppliesOnStartup()
    {
        var context = GenerationTestHarness.VerticalSliceContext();
        var files = GenerationTestHarness.PersistenceSolutionFiles(context, "marten", GenerationTestHarness.InvoiceFeature(), DatabaseApplyMode.OnStartup);
        var content = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Persistence/PersistenceRegistration.cs");

        Assert.Contains("options.AutoCreateSchemaObjects = JasperFx.AutoCreate.All;", content);
        Assert.Contains("ApplyAllDatabaseChangesOnStartup()", content);
    }

    [Theory]
    [InlineData(DatabaseApplyMode.Manual)]
    [InlineData(DatabaseApplyMode.OnGenerate)]
    public void NonStartupApplyMode_MartenLeavesAutoCreateSchemaObjectsAtCreateOrUpdateAndDoesNotApplyOnStartup(DatabaseApplyMode applyMode)
    {
        var context = GenerationTestHarness.VerticalSliceContext();
        var files = GenerationTestHarness.PersistenceSolutionFiles(context, "marten", GenerationTestHarness.InvoiceFeature(), applyMode);
        var content = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Persistence/PersistenceRegistration.cs");

        Assert.Contains("options.AutoCreateSchemaObjects = JasperFx.AutoCreate.CreateOrUpdate;", content);
        Assert.DoesNotContain("ApplyAllDatabaseChangesOnStartup()", content);
    }
}
