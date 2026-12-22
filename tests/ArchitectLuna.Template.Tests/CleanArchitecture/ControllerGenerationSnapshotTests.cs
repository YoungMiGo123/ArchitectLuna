using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.CleanArchitecture;

/// <summary>
/// Controllers style in the clean-architecture profile: the feature's one controller lands in the
/// Api project, uses the Contracts DTOs, and exposes the same URLs as the Minimal API style.
/// </summary>
public sealed class ControllerGenerationSnapshotTests
{
    private const string Api = "src/BillingService.Api";
    private const string Controller = $"{Api}/Features/Invoices/InvoicesController.cs";

    [Theory]
    [InlineData("mediator", "efcore-postgres")]
    [InlineData("wolverine", "efcore-sqlserver")]
    public void Controller_IsGeneratedInTheApiProject(string adapter, string persistence)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), adapter, persistence, GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);
        var paths = files.Select(f => f.RelativePath).ToHashSet();

        Assert.Contains(Controller, paths);
        Assert.Single(paths, p => p.EndsWith("Controller.cs", StringComparison.Ordinal));
        Assert.DoesNotContain(paths, p => p.EndsWith("Endpoint.cs", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Controller_UsesContractsDtosAndTheActionResultExtensions(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), adapter, "efcore-postgres", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers);

        var controller = GenerationTestHarness.ContentOf(files, Controller);
        Assert.Contains("namespace BillingService.Api.Features.Invoices;", controller);
        Assert.Contains("using BillingService.Application.Features.Invoices.CreateInvoice.Contracts;", controller);
        Assert.Contains("using BillingService.Application.Features.Invoices.GetAllInvoices;", controller);
        Assert.Contains("[ApiController]", controller);
        Assert.Contains("[Route(\"api/[controller]\")]", controller);
        Assert.Contains("result.ToCreatedActionResponse(", controller);
        Assert.Contains("result.ToNoContentActionResponse()", controller);
        Assert.Contains("ApiResponse<CreateInvoiceResponse>", controller);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Routes_AreIdenticalBetweenMinimalApiAndControllersStyles(string adapter)
    {
        var minimalApi = HttpSurface.MinimalApi(GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), adapter, "efcore-postgres", GenerationTestHarness.InvoiceFeature(), ApiStyle.MinimalApi));
        var controllers = HttpSurface.Controllers(GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), adapter, "efcore-postgres", GenerationTestHarness.InvoiceFeature(), ApiStyle.Controllers));

        Assert.Equal(5, minimalApi.Count);
        Assert.Equal(minimalApi, controllers);
    }
}
