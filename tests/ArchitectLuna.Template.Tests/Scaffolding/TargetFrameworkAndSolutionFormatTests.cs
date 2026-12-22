using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Cli.Scaffolding;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>
/// Scaffolds pin every NuGet package per target framework (.NET 10 is the floor and default), and
/// work with both .slnx and .sln solution files. An unpinned `dotnet add package` resolved
/// Microsoft.AspNetCore.Mvc.Testing 11.x (net11.0-only) and broke `new api` on .NET 10; a
/// hardcoded "{name}.sln" made `dotnet format` and the Dockerfile's restore miss .slnx solutions.
/// </summary>
public sealed class TargetFrameworkAndSolutionFormatTests
{
    public static IEnumerable<object[]> Frameworks() => TargetFrameworks.Supported.Select(f => new object[] { f });

    [Fact]
    public void Net10_IsTheDefaultAndTheFloor()
    {
        Assert.Equal("net10.0", TargetFrameworks.Default);
        Assert.Equal(10, TargetFrameworks.Supported.Min(TargetFrameworks.MajorVersion));
        Assert.Contains("net11.0", TargetFrameworks.Supported);
    }

    [Theory]
    [MemberData(nameof(Frameworks))]
    public void EveryPackageAnyScaffoldAdds_HasAPinnedVersion(string framework)
    {
        var packages = new List<string>();
        foreach (var provider in PersistenceRegistry.KnownProviders)
        {
            var persistence = PersistenceRegistry.Resolve(provider);
            packages.AddRange(persistence.RequiredPackages);
            packages.AddRange(persistence.ApplicationRequiredPackages);
            foreach (var adapter in AdapterRegistry.KnownAdapters)
            {
                packages.AddRange(AdapterRegistry.Resolve(adapter, persistence).RequiredPackages);
            }
        }

        packages.AddRange(SolutionScaffolder.SharedApiPackages);
        packages.AddRange(SolutionScaffolder.ClassLibraryExtensionPackages);
        packages.AddRange(TestProjectScaffolder.ApiTestPackages);
        packages.AddRange(TestProjectScaffolder.UnitTestPackages);

        foreach (var package in packages.Distinct())
        {
            var version = TargetFrameworks.PackageVersion(framework, package);
            Assert.Matches(@"^\d+\.\d+\.\d+$", version);
        }
    }

    [Fact]
    public void Net10_UsesThe10xLineOfFrameworkCoupledPackages()
    {
        foreach (var package in new[] { "Microsoft.AspNetCore.Mvc.Testing", "Microsoft.EntityFrameworkCore", "Npgsql.EntityFrameworkCore.PostgreSQL", "Microsoft.Extensions.DependencyInjection.Abstractions" })
        {
            Assert.StartsWith("10.", TargetFrameworks.PackageVersion("net10.0", package));
            Assert.StartsWith("11.", TargetFrameworks.PackageVersion("net11.0", package));
        }
    }

    [Fact]
    public void UnpinnedPackage_FailsFastWithAClearError()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => TargetFrameworks.PackageVersion("net10.0", "Some.Unknown.Package"));
        Assert.Contains("no pinned version", ex.Message);
    }

    [Fact]
    public void UnsupportedFramework_IsRejected()
    {
        Assert.False(TargetFrameworks.IsSupported("net9.0"));
        Assert.Throws<InvalidOperationException>(() => TargetFrameworks.PackageVersion("net9.0", "xunit"));
    }

    [Theory]
    [InlineData("net10.0")]
    [InlineData("net11.0")]
    public void DirectoryBuildProps_TargetsTheChosenFramework(string framework)
    {
        Assert.Contains($"<TargetFramework>{framework}</TargetFramework>", ProjectFiles.DirectoryBuildProps(framework));
    }

    [Theory]
    [InlineData("Billing.slnx", "net10.0", "10.0")]
    [InlineData("Billing.sln", "net11.0", "11.0")]
    public void Dockerfile_RestoresTheRealSolutionFile_WithMatchingImages(string solutionFile, string framework, string tag)
    {
        var dockerfile = InfrastructureFiles.Dockerfile("Billing", solutionFile, framework);

        Assert.Contains($"RUN dotnet restore \"{solutionFile}\"", dockerfile);
        Assert.Contains($"mcr.microsoft.com/dotnet/sdk:{tag}", dockerfile);
        Assert.Contains($"mcr.microsoft.com/dotnet/aspnet:{tag}", dockerfile);
    }

    [Theory]
    [InlineData("slnx", SolutionFormat.Slnx, ".slnx")]
    [InlineData("sln", SolutionFormat.Sln, ".sln")]
    [InlineData("SLN", SolutionFormat.Sln, ".sln")]
    public void SolutionFormat_Parses(string value, SolutionFormat expected, string extension)
    {
        Assert.Equal(expected, SolutionFiles.Parse(value));
        Assert.Equal(extension, SolutionFiles.Extension(expected));
    }

    [Theory]
    [InlineData(".slnx")]
    [InlineData(".sln")]
    public void Find_LocatesEitherSolutionFormat(string extension)
    {
        var root = Directory.CreateTempSubdirectory("luna-sln-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(root, "Billing" + extension), string.Empty);
            Assert.Equal("Billing" + extension, SolutionFiles.Find(root, "Billing"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Find_ReturnsNull_WhenThereIsNoSolutionFile()
    {
        var root = Directory.CreateTempSubdirectory("luna-sln-").FullName;
        try
        {
            Assert.Null(SolutionFiles.Find(root, "Billing"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
