using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.VerticalSlice;

/// <summary>
/// docs/requirements/004-standards-return-types.md §17: Controllers-style generation must produce
/// [ApiController] classes with the same envelope/status-code contract as Minimal API, and the
/// two styles must expose byte-identical routes for the same feature (URL parity is a hard
/// requirement — clients should never see a different URL shape depending on --api-style).
/// </summary>
public sealed class ControllerGenerationSnapshotTests
{
    private const string Features = "src/BillingService.Api/Features/Invoices";

    /// <summary>One controller per route group: InvoicesController's partial parts, one file per action, plus the shell.</summary>
    private const string ControllerParts = "src/BillingService.Api/Controllers/Invoices";

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Controllers_AreGeneratedInsteadOfEndpoints(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);
        var paths = files.Select(f => f.RelativePath).ToHashSet();

        foreach (var operation in new[] { "CreateInvoice", "UpdateInvoice", "DeleteInvoice", "GetInvoiceById", "GetAllInvoices" })
        {
            Assert.Contains($"{ControllerParts}/{operation}.cs", paths);
            Assert.DoesNotContain($"{Features}/{operation}/{operation}Endpoint.cs", paths);
        }
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Controllers_CarryApiControllerAttributeAndCorrectHttpVerbAttributes(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);

        var shell = GenerationTestHarness.ContentOf(files, $"{ControllerParts}/InvoicesController.cs");
        Assert.Contains("[ApiController]", shell);
        Assert.Matches(@"public sealed partial class InvoicesController\((ISender sender|IMessageBus bus)\) : ControllerBase", shell);

        var create = GenerationTestHarness.ContentOf(files, $"{ControllerParts}/CreateInvoice.cs");
        Assert.Contains("public sealed partial class InvoicesController", create);
        Assert.Contains("public async Task<IActionResult> CreateInvoice(", create);
        Assert.Contains("[Route(\"api/[controller]\")]", shell);
        Assert.Contains("[HttpPost]", create);
        Assert.Equal("POST /api/invoices", GenerationTestHarness.ControllerRoute(files, ControllerParts, "CreateInvoice"));

        var update = GenerationTestHarness.ContentOf(files, $"{ControllerParts}/UpdateInvoice.cs");
        Assert.Contains("[HttpPut(\"{id}\")]", update);

        var delete = GenerationTestHarness.ContentOf(files, $"{ControllerParts}/DeleteInvoice.cs");
        Assert.Contains("[HttpDelete(\"{id}\")]", delete);

        var getById = GenerationTestHarness.ContentOf(files, $"{ControllerParts}/GetInvoiceById.cs");
        Assert.Contains("[HttpGet(\"{id}\")]", getById);

        var getAll = GenerationTestHarness.ContentOf(files, $"{ControllerParts}/GetAllInvoices.cs");
        Assert.Contains("[HttpGet]", getAll);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Controllers_DeclareProducesResponseTypeForSuccessAndEveryFailureShape(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);

        var create = GenerationTestHarness.ContentOf(files, $"{ControllerParts}/CreateInvoice.cs");
        Assert.Contains("[ProducesResponseType(typeof(ApiResponse<CreateInvoiceResponse>), StatusCodes.Status201Created)]", create);
        Assert.Contains("[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]", create);
        Assert.Contains("[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]", create);
        Assert.Contains("[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]", create);
        Assert.Contains("[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]", create);

        var delete = GenerationTestHarness.ContentOf(files, $"{ControllerParts}/DeleteInvoice.cs");
        Assert.Contains("[ProducesResponseType(StatusCodes.Status204NoContent)]", delete);
        Assert.Contains("[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]", delete);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Controllers_UseActionResultExtensions_NotTheMinimalApiOnes(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);

        Assert.Contains("result.ToCreatedActionResponse(value => $\"/api/invoices/{value.Id}\", value => value.ToResponse())", GenerationTestHarness.ContentOf(files, $"{ControllerParts}/CreateInvoice.cs"));
        Assert.Contains("result.ToOkActionResponse(value => value.ToResponse())", GenerationTestHarness.ContentOf(files, $"{ControllerParts}/UpdateInvoice.cs"));
        Assert.Contains("result.ToNoContentActionResponse()", GenerationTestHarness.ContentOf(files, $"{ControllerParts}/DeleteInvoice.cs"));
        Assert.Contains("result.ToOkActionResponse(value => value.ToResponse())", GenerationTestHarness.ContentOf(files, $"{ControllerParts}/GetInvoiceById.cs"));
        Assert.Contains("result.ToOkActionResponse(value => new", GenerationTestHarness.ContentOf(files, $"{ControllerParts}/GetAllInvoices.cs"));

        foreach (var operation in new[] { "CreateInvoice", "UpdateInvoice", "DeleteInvoice", "GetInvoiceById", "GetAllInvoices" })
        {
            var controller = GenerationTestHarness.ContentOf(files, $"{ControllerParts}/{operation}.cs");
            Assert.DoesNotContain("ToOkResponse", controller);
            Assert.DoesNotContain("ToCreatedResponse", controller);
            Assert.DoesNotContain("ToNoContentResponse", controller);
        }
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Controllers_ValidationFailures_UseTheActionResultValidationMapper(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);

        var create = GenerationTestHarness.ContentOf(files, $"{ControllerParts}/CreateInvoice.cs");
        Assert.Contains("validationResult.ToValidationActionErrorResponse()", create);
        Assert.DoesNotContain("ToValidationErrorResponse()", create);
        Assert.DoesNotContain("Results.ValidationProblem(", create);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Routes_AreIdenticalBetweenMinimalApiAndControllersStyles(string adapter)
    {
        var minimalApiFiles = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.MinimalApi);
        var controllerFiles = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);

        var routes = new (string Operation, string MinimalApiPattern, string ControllerPattern)[]
        {
            ("CreateInvoice", "MapPost(\"/api/invoices\"", "POST /api/invoices"),
            ("UpdateInvoice", "MapPut(\"/api/invoices/{id}\"", "PUT /api/invoices/{id}"),
            ("DeleteInvoice", "MapDelete(\"/api/invoices/{id}\"", "DELETE /api/invoices/{id}"),
            ("GetInvoiceById", "MapGet(\"/api/invoices/{id}\"", "GET /api/invoices/{id}"),
            ("GetAllInvoices", "MapGet(\"/api/invoices\"", "GET /api/invoices"),
        };

        foreach (var (operation, minimalApiPattern, controllerPattern) in routes)
        {
            var minimalApiContent = GenerationTestHarness.ContentOf(minimalApiFiles, $"{Features}/{operation}/{operation}Endpoint.cs");
            Assert.Contains(minimalApiPattern, minimalApiContent);

            // The URL the controller serves ([Route] on the class + the action's own segment) must be
            // exactly the Minimal API route.
            Assert.Equal(controllerPattern, GenerationTestHarness.ControllerRoute(controllerFiles, ControllerParts, operation));
            Assert.Equal(ExtractRoute(minimalApiPattern), controllerPattern.Split(' ')[1]);
        }
    }

    private static string ExtractRoute(string mappingPattern)
    {
        var start = mappingPattern.IndexOf('"') + 1;
        var end = mappingPattern.LastIndexOf('"');
        return mappingPattern.Substring(start, end - start);
    }
}
