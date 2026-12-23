using ArchitectLuna.Cli.Commands;
using ArchitectLuna.Cli.Scaffolding;
using Xunit;

namespace ArchitectLuna.Template.Tests.AiNative;

/// <summary>docs/plans/017, gaps 9 and 10.</summary>
public sealed class SmallFixesTests
{
    [Fact]
    public void SpecInit_TakesTheFramework()
    {
        var starter = SpecInitCommand.Starter("Shop", null, "efcore-postgres", null, null, writeSchemaHint: false, framework: "net11.0");

        Assert.Equal("net11.0", SpecInitCommand.CheckStarter(starter).Spec!.Framework);
    }

    [Fact]
    public void Net11_GetsNoReferenceToWhatItShips()
    {
        const string project = "<Project Sdk=\"Microsoft.NET.Sdk\">\n</Project>";
        string[] packages = ["Microsoft.Extensions.DependencyInjection.Abstractions", "Microsoft.Extensions.Configuration.Abstractions", "Microsoft.EntityFrameworkCore"];

        var net11 = ProjectFiles.WithPackageReferences(project, packages, "net11.0");
        var net10 = ProjectFiles.WithPackageReferences(project, packages, "net10.0");

        Assert.DoesNotContain("Abstractions", net11);
        Assert.Contains("Microsoft.EntityFrameworkCore", net11);
        Assert.Contains("Microsoft.Extensions.DependencyInjection.Abstractions", net10);
    }
}
