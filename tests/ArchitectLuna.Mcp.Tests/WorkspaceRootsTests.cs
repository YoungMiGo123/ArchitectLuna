using Xunit;

namespace ArchitectLuna.Mcp.Tests;

public sealed class WorkspaceRootsTests
{
    [Fact]
    public void RelativePaths_ResolveAgainstTheFirstRoot()
    {
        using var temp = new TempFolder();
        var roots = new WorkspaceRoots([temp.Path]);

        Assert.Equal(temp.Combine("specs", "billing.yaml"), roots.Resolve("specs/billing.yaml", "Spec path"));
        Assert.Equal(temp.Path, roots.Resolve(".", "Folder"));
    }

    [Theory]
    [InlineData("../outside.yaml")]
    [InlineData("specs/../../outside.yaml")]
    public void PathsThatClimbOut_AreRefused(string path)
    {
        using var temp = new TempFolder();
        var roots = new WorkspaceRoots([temp.Combine("inner")]);

        Assert.Throws<OutsideWorkspaceException>(() => roots.Resolve(path, "Spec path"));
    }

    [Fact]
    public void AbsolutePathsOutsideEveryRoot_AreRefused_AndSiblingPrefixesDontCount()
    {
        using var temp = new TempFolder();
        var roots = new WorkspaceRoots([temp.Combine("work")]);

        Assert.Throws<OutsideWorkspaceException>(() => roots.Resolve(temp.Combine("work-other", "x.yaml"), "Spec path"));
        Assert.Throws<OutsideWorkspaceException>(() => roots.Resolve("/etc/passwd", "Spec path"));
        Assert.True(roots.IsInside(temp.Combine("work", "a", "b.yaml")));
    }

    [Fact]
    public void AnyOfSeveralRoots_IsAllowed()
    {
        using var temp = new TempFolder();
        var roots = new WorkspaceRoots([temp.Combine("one"), temp.Combine("two")]);

        Assert.True(roots.IsInside(temp.Combine("two", "spec.yaml")));
        Assert.Equal(temp.Combine("one", "spec.yaml"), roots.Resolve("spec.yaml", "Spec path"));
    }

    [Fact]
    public void ASymlinkInsideTheRootThatPointsOutside_IsRefused()
    {
        if (OperatingSystem.IsWindows())
        {
            return; // creating symlinks needs extra rights on Windows
        }

        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.Combine("work"));
        Directory.CreateDirectory(temp.Combine("elsewhere"));
        Directory.CreateSymbolicLink(temp.Combine("work", "escape"), temp.Combine("elsewhere"));
        var roots = new WorkspaceRoots([temp.Combine("work")]);

        Assert.Throws<OutsideWorkspaceException>(() => roots.Resolve("escape/spec.yaml", "Spec path"));
    }

    [Fact]
    public void Options_ParseRootsAndHttp_AndRejectUnknownOptions()
    {
        var options = ServerOptions.Parse(["--root", "/a", "--root", "/b", "--http", "--url", "http://127.0.0.1:6000"]);

        Assert.Equal(["/a", "/b"], options.Roots);
        Assert.True(options.Http);
        Assert.Equal("http://127.0.0.1:6000", options.Url);
        Assert.Throws<ArgumentException>(() => ServerOptions.Parse(["--bogus"]));
        Assert.Throws<ArgumentException>(() => ServerOptions.Parse(["--root"]));
    }
}
