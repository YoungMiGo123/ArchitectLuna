using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.CleanArchitecture;

/// <summary>
/// docs/requirements/004-standards-return-types.md §17, clean-architecture profile: Controllers
/// style must work identically across the split-project layout — controllers land in the Api
/// project, use the Contracts DTOs, and produce the same envelope/status-code contract as the
/// vertical-slice profile.
/// </summary>
public sealed class ControllerGenerationSnapshotTests
{
    private const string Api = "src/BillingService.Api";

    [Theory]
    [InlineData("mediator", "efcore-postgres")]
    [InlineData("wolverine", "efcore-sqlserver")]
    public void Controllers_AreGeneratedInTheApiProject(string adapter, string persistence)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), adapter, persistence, GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);
        var paths = files.Select(f => f.RelativePath).ToHashSet();

        foreach (var operation in new[] { "CreateInvoice", "UpdateInvoice", "DeleteInvoice", "GetInvoiceById", "GetAllInvoices" })
        {
            Assert.Contains($"{Api}/Controllers/Invoices/{operation}.cs", paths);
            Assert.DoesNotContain($"{Api}/Features/Invoices/{operation}/{operation}Endpoint.cs", paths);
        }
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Controllers_UseContractsDtosAndTheActionResultExtensions(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), adapter, "efcore-postgres", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);

        var create = GenerationTestHarness.ContentOf(files, $"{Api}/Controllers/Invoices/CreateInvoice.cs");
        Assert.Contains("using BillingService.Application.Features.Invoices.CreateInvoice.Contracts;", create);
        Assert.Contains("[ApiController]", GenerationTestHarness.ContentOf(files, $"{Api}/Controllers/Invoices/InvoicesController.cs"));
        Assert.Contains("[HttpPost]", create);
        Assert.DoesNotContain("ISender sender,", create);
        Assert.DoesNotContain("IMessageBus bus,", create);
        Assert.Contains("result.ToCreatedActionResponse(", create);
        Assert.Contains("ApiResponse<CreateInvoiceResponse>", create);

        var delete = GenerationTestHarness.ContentOf(files, $"{Api}/Controllers/Invoices/DeleteInvoice.cs");
        Assert.Contains("result.ToNoContentActionResponse()", delete);
        Assert.DoesNotContain("result.ToProblem()", delete);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Routes_AreIdenticalBetweenMinimalApiAndControllersStyles(string adapter)
    {
        var minimalApiFiles = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), adapter, "efcore-postgres", GenerationTestHarness.InvoiceFeature(), ApiStyle.MinimalApi);
        var controllerFiles = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), adapter, "efcore-postgres", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);

        Assert.Contains("MapGet(\"/api/invoices/{id}\"", GenerationTestHarness.ContentOf(minimalApiFiles, $"{Api}/Features/Invoices/GetInvoiceById/GetInvoiceByIdEndpoint.cs"));
        Assert.Equal("GET /api/invoices/{id}", GenerationTestHarness.ControllerRoute(controllerFiles, $"{Api}/Controllers/Invoices", "GetInvoiceById"));

        Assert.Contains("MapGet(\"/api/invoices\"", GenerationTestHarness.ContentOf(minimalApiFiles, $"{Api}/Features/Invoices/GetAllInvoices/GetAllInvoicesEndpoint.cs"));
        Assert.Equal("GET /api/invoices", GenerationTestHarness.ControllerRoute(controllerFiles, $"{Api}/Controllers/Invoices", "GetAllInvoices"));
    }
}
