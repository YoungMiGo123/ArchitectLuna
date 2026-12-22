using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.VerticalSlice;

/// <summary>
/// Controllers style: one <c>[ApiController]</c> per route group holding every command and
/// query, routed with <c>[Route("api/[controller]")]</c>, with the same URLs, success envelope and
/// Problem Details failures as the Minimal API style (URL parity is a hard requirement — clients
/// should never see a different URL shape depending on the api style). Validation is never called
/// by hand in a controller: it runs in the dispatcher pipeline.
/// </summary>
public sealed class ControllerGenerationSnapshotTests
{
    private const string Features = "src/BillingService.Api/Features/Invoices";
    private const string Controller = $"{Features}/InvoicesController.cs";

    private static readonly string[] Operations = { "CreateInvoice", "UpdateInvoice", "DeleteInvoice", "GetInvoiceById", "GetAllInvoices" };

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void SingleEntityFeature_HasOneController_HoldingEveryCommandAndQuery(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);
        var paths = files.Select(f => f.RelativePath).ToHashSet();

        Assert.Single(paths, p => p.EndsWith("Controller.cs", StringComparison.Ordinal));
        Assert.Contains(Controller, paths);
        foreach (var operation in Operations)
        {
            Assert.DoesNotContain($"{Features}/{operation}/{operation}Controller.cs", paths);
            Assert.DoesNotContain($"{Features}/{operation}/{operation}Endpoint.cs", paths);
        }

        var controller = GenerationTestHarness.ContentOf(files, Controller);
        foreach (var operation in Operations)
        {
            Assert.Contains($"public async Task<IActionResult> {operation}(", controller);
        }
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Controller_IsAnApiControllerUnderApiControllerName(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);
        var controller = GenerationTestHarness.ContentOf(files, Controller);

        Assert.Contains("[ApiController]", controller);
        Assert.Contains("[Route(\"api/[controller]\")]", controller);
        Assert.Contains("public sealed class InvoicesController : ControllerBase", controller);
        Assert.Contains("[HttpPost]", controller);
        Assert.Contains("[HttpPut(\"{id}\")]", controller);
        Assert.Contains("[HttpDelete(\"{id}\")]", controller);
        Assert.Contains("[HttpGet(\"{id}\")]", controller);
        Assert.Contains("[HttpGet]", controller);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Controller_DeclaresTheEnvelopeOnSuccessAndProblemDetailsOnFailure(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);
        var controller = GenerationTestHarness.ContentOf(files, Controller);

        Assert.Contains("[ProducesResponseType(typeof(ApiResponse<CreateInvoiceResponse>), StatusCodes.Status201Created)]", controller);
        Assert.Contains("[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]", controller);
        Assert.Contains("[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]", controller);
        Assert.Contains("[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]", controller);
        Assert.Contains("[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]", controller);
        Assert.Contains("[ProducesResponseType(StatusCodes.Status204NoContent)]", controller);
        Assert.DoesNotContain("ApiResponse<object>", controller);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Controller_UsesActionResultExtensions_NotTheMinimalApiOnes(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);
        var controller = GenerationTestHarness.ContentOf(files, Controller);

        Assert.Contains("result.ToCreatedActionResponse(value => $\"/api/invoices/{value.Id}\", value => value.ToResponse())", controller);
        Assert.Contains("result.ToOkActionResponse(value => value.ToResponse())", controller);
        Assert.Contains("result.ToNoContentActionResponse()", controller);
        Assert.Contains("result.ToOkActionResponse(value => new", controller);
        Assert.DoesNotContain("ToOkResponse(", controller);
        Assert.DoesNotContain("ToCreatedResponse(", controller);
        Assert.DoesNotContain("ToNoContentResponse(", controller);
    }

    [Theory]
    [InlineData("mediator", ApiStyle.Controllers)]
    [InlineData("wolverine", ApiStyle.Controllers)]
    [InlineData("mediator", ApiStyle.MinimalApi)]
    [InlineData("wolverine", ApiStyle.MinimalApi)]
    public void HttpCode_NeverValidatesByHand(string adapter, ApiStyle apiStyle)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), apiStyle);

        foreach (var file in files.Where(f => f.RelativePath.EndsWith("Controller.cs", StringComparison.Ordinal) || f.RelativePath.EndsWith("Endpoint.cs", StringComparison.Ordinal)))
        {
            Assert.DoesNotContain("IValidator<", file.Content);
            Assert.DoesNotContain("ValidateAsync", file.Content);
            Assert.DoesNotContain("using FluentValidation;", file.Content);
        }
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Routes_AreIdenticalBetweenMinimalApiAndControllersStyles(string adapter)
    {
        var minimalApi = HttpSurface.MinimalApi(GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.MinimalApi));
        var controllers = HttpSurface.Controllers(GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers));

        Assert.Equal(5, minimalApi.Count);
        Assert.Equal(minimalApi, controllers);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Routes_StayIdentical_ForASecondEntityBespokeOperationsAndAMultiWordFeature(string adapter)
    {
        var feature = new FeatureModel { Name = "PurchaseOrders" };
        foreach (var name in new[] { "PurchaseOrder", "LineItem" })
        {
            var entity = new EntityModel { Name = name, Fields = new List<FieldModel> { new() { Name = "Description", Type = "string" } } };
            feature.Entities.Add(entity);
            var (commands, queries) = CrudSynthesizer.SynthesizeCrud(entity);
            feature.Commands.AddRange(commands);
            feature.Queries.AddRange(queries);
        }

        feature.Commands.Add(new CommandModel { Name = "ApproveOrder", Kind = CommandKind.Update, Fields = { new FieldModel { Name = "Id", Type = "Guid" }, new FieldModel { Name = "Note", Type = "string" } } });
        feature.Commands.Add(new CommandModel { Name = "ImportOrders", Kind = CommandKind.Create, Route = "/api/imports/orders", Fields = { new FieldModel { Name = "Source", Type = "string" } } });
        feature.Queries.Add(new QueryModel { Name = "FindByCustomer", Params = { new ParamModel { Name = "CustomerId", Type = "Guid" } } });

        var minimalApi = HttpSurface.MinimalApi(GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", feature, ApiStyle.MinimalApi));
        var controllerFiles = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", feature, ApiStyle.Controllers);
        var controllers = HttpSurface.Controllers(controllerFiles);

        Assert.Equal(13, minimalApi.Count);
        Assert.Equal(minimalApi, controllers);
        Assert.Contains("POST /api/purchase-orders/line-items", controllers);
        Assert.Contains("POST /api/imports/orders", controllers);

        var controller = GenerationTestHarness.ContentOf(controllerFiles, "src/BillingService.Api/Features/PurchaseOrders/PurchaseOrdersController.cs");
        Assert.Contains("[HttpPost(\"/api/imports/orders\")]", controller);
    }
}
