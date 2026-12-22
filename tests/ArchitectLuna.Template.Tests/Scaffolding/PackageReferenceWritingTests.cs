using ArchitectLuna.Cli.Scaffolding;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>
/// Scaffolding writes pinned PackageReferences straight into each .csproj instead of running
/// `dotnet add package` (a full NuGet restore) once per package. The result has to match what
/// `dotnet add package --version` wrote, byte for byte, so generated solutions don't change.
/// </summary>
public sealed class PackageReferenceWritingTests
{
    private static readonly string NL = Environment.NewLine;

    [Fact]
    public void ProjectWithChildren_GetsOneSortedItemGroupAfterABlankLine()
    {
        var csproj = ProjectFiles.ClassLibrary(new[] { "../Domain/Domain.csproj" });

        var result = ProjectFiles.WithPackageReferences(csproj, new[] { "Serilog.Sinks.Console", "FluentValidation" }, "net10.0");

        var expected =
            "<Project Sdk=\"Microsoft.NET.Sdk\">" + NL + NL +
            "  <ItemGroup>" + NL +
            "    <ProjectReference Include=\"../Domain/Domain.csproj\" />" + NL +
            "  </ItemGroup>" + NL + NL +
            "  <ItemGroup>" + NL +
            "    <PackageReference Include=\"FluentValidation\" Version=\"12.2.0\" />" + NL +
            "    <PackageReference Include=\"Serilog.Sinks.Console\" Version=\"6.1.2\" />" + NL +
            "  </ItemGroup>" + NL + NL +
            "</Project>";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ProjectWithNoChildren_GetsTheItemGroupWithoutBlankLines()
    {
        var result = ProjectFiles.WithPackageReferences(ProjectFiles.WebProject(), new[] { "Swashbuckle.AspNetCore" }, "net10.0");

        var expected =
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\">" + NL +
            "  <ItemGroup>" + NL +
            "    <PackageReference Include=\"Swashbuckle.AspNetCore\" Version=\"11.0.1\" />" + NL +
            "  </ItemGroup>" + NL +
            "</Project>";
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("Mediator.SourceGenerator")]
    [InlineData("Microsoft.EntityFrameworkCore.Design")]
    [InlineData("xunit.runner.visualstudio")]
    public void DevelopmentDependencies_GetPrivateAssetMetadata(string package)
    {
        var result = ProjectFiles.WithPackageReferences(ProjectFiles.TestProject(), new[] { package }, "net10.0");

        Assert.Contains($"<PackageReference Include=\"{package}\" Version=\"{TargetFrameworks.PackageVersion("net10.0", package)}\">", result);
        Assert.Contains("<IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>", result);
        Assert.Contains("<PrivateAssets>all</PrivateAssets>", result);
    }

    [Fact]
    public void DuplicatesAreWrittenOnce_AndNoPackagesLeavesTheFileUnchanged()
    {
        var csproj = ProjectFiles.ClassLibrary();

        Assert.Equal(csproj, ProjectFiles.WithPackageReferences(csproj, Array.Empty<string>(), "net10.0"));
        var result = ProjectFiles.WithPackageReferences(csproj, new[] { "xunit", "xunit" }, "net10.0");
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(result, "Include=\"xunit\""));
    }

    [Fact]
    public void UnpinnedPackage_StillFailsFast()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ProjectFiles.WithPackageReferences(ProjectFiles.ClassLibrary(), new[] { "Some.Unknown.Package" }, "net10.0"));
    }
}
