using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.Scaffolding;

/// <summary>
/// Story 1.7: generated solutions use Mediator (MIT) instead of MediatR (commercial licence from
/// v13), and the old `mediatr` value stops with guidance instead of half-converting a project.
/// </summary>
public sealed class MediatorAdapterTests
{
    [Theory]
    [InlineData("in-memory")]
    [InlineData("efcore-postgres")]
    [InlineData("marten")]
    public void GeneratedOutput_NeverMentionsMediatR(string persistence)
    {
        var context = GenerationTestHarness.CleanArchitectureContext();
        var files = GenerationTestHarness.GenerateFeature(context, "mediator", persistence, GenerationTestHarness.InvoiceFeature())
            .Concat(FoundationFiles.BuildAll(context, "mediator"));

        foreach (var file in files)
        {
            Assert.DoesNotContain("MediatR", file.Content);
        }
    }

    [Fact]
    public void Handlers_UseMediatorValueTaskShape()
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), "mediator", "in-memory", GenerationTestHarness.InvoiceFeature());
        var handler = files.Single(f => f.RelativePath.EndsWith("CreateInvoiceHandler.cs", StringComparison.Ordinal)).Content;

        Assert.Contains("using Mediator;", handler);
        Assert.Contains("IRequestHandler<CreateInvoiceCommand, Result<CreateInvoiceResult>>", handler);
        Assert.Contains("public async ValueTask<Result<CreateInvoiceResult>> Handle(", handler);
    }

    [Fact]
    public void AddApplication_RegistersMediatorScoped()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.CleanArchitectureContext(), "mediator");
        var di = files.Single(f => f.RelativePath.EndsWith("ApplicationDependencyInjection.cs", StringComparison.Ordinal)).Content;

        Assert.Contains("services.AddMediator((MediatorOptions options) =>", di);
        Assert.Contains("options.ServiceLifetime = ServiceLifetime.Scoped;", di);
        Assert.Contains("options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];", di);
    }

    [Fact]
    public void Packages_ArePinnedMediatorPackages()
    {
        var adapter = AdapterRegistry.Resolve("mediator");

        Assert.Contains("Mediator.Abstractions", adapter.RequiredPackages);
        Assert.Contains("Mediator.SourceGenerator", adapter.RequiredPackages);
        Assert.DoesNotContain(adapter.RequiredPackages, p => p.StartsWith("MediatR", StringComparison.Ordinal));
        foreach (var framework in TargetFrameworks.Supported)
        {
            Assert.Equal("3.0.2", TargetFrameworks.PackageVersion(framework, "Mediator.Abstractions"));
            Assert.Equal("3.0.2", TargetFrameworks.PackageVersion(framework, "Mediator.SourceGenerator"));
        }
    }

    [Fact]
    public void RetiredMediatRName_GivesReplacementGuidance()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => AdapterRegistry.Resolve("mediatr"));
        Assert.Contains("replaced by 'mediator'", ex.Message);
        Assert.Contains("Mediator.SourceGenerator", ex.Message);

        var spec = SpecLoader.Load("solution: Shop\nadapter: mediatr\n", SpecApplier.Vocabulary);
        var error = Assert.Single(spec.Errors);
        Assert.StartsWith("spec.adapter (line 2): The 'mediatr' adapter was replaced by 'mediator'", error);
    }

    [Fact]
    public void SpecDefaultAdapter_IsMediator()
    {
        Assert.Equal("mediator", SpecLoader.Load("solution: Shop\n", SpecApplier.Vocabulary).Spec!.Adapter);
    }
}
