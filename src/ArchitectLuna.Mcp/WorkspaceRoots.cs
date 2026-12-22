namespace ArchitectLuna.Mcp;

/// <summary>
/// The folders the server may read specs from and write solutions into. Every path a tool takes is
/// resolved against the first root (when relative) and must land inside one of the roots, so an
/// agent can never make the server write outside the folder it was started for.
/// <para>
/// Roots come from <c>--root</c> (repeatable) or the <c>ARCHITECT_LUNA_MCP_ROOTS</c> environment
/// variable (separated by the platform's path separator); with neither, the server's current folder.
/// </para>
/// </summary>
public sealed class WorkspaceRoots
{
    public const string EnvironmentVariable = "ARCHITECT_LUNA_MCP_ROOTS";

    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public WorkspaceRoots(IEnumerable<string> roots)
    {
        var list = roots
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => Normalize(Path.GetFullPath(r)))
            .Distinct(StringComparer.FromComparison(PathComparison))
            .ToList();
        if (list.Count == 0)
        {
            throw new ArgumentException("At least one workspace root is needed.", nameof(roots));
        }

        Roots = list;
    }

    public IReadOnlyList<string> Roots { get; }

    public string Primary => Roots[0];

    /// <summary>Roots from the command line, else the environment variable, else the current folder.</summary>
    public static WorkspaceRoots From(IReadOnlyList<string> commandLineRoots)
    {
        if (commandLineRoots.Count > 0)
        {
            return new WorkspaceRoots(commandLineRoots);
        }

        var fromEnvironment = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return new WorkspaceRoots(fromEnvironment.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        return new WorkspaceRoots(new[] { Directory.GetCurrentDirectory() });
    }

    /// <summary>
    /// The full path for <paramref name="path"/> (relative paths start at the first root), or
    /// <see cref="OutsideWorkspaceException"/> when it falls outside every root.
    /// </summary>
    public string Resolve(string path, string what)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException($"{what} is empty.");
        }

        var full = Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(Primary, path));
        EnsureInside(full, what);
        return full;
    }

    /// <summary>Throws <see cref="OutsideWorkspaceException"/> unless <paramref name="fullPath"/> is a root or below one.</summary>
    public void EnsureInside(string fullPath, string what)
    {
        if (!IsInside(fullPath))
        {
            throw new OutsideWorkspaceException(
                $"{what} '{fullPath}' is outside the folders this server may use ({string.Join(", ", Roots)}). " +
                "Use a path inside one of them, or restart the server with --root <folder>.");
        }
    }

    public bool IsInside(string fullPath)
    {
        var candidate = Normalize(Path.GetFullPath(fullPath));
        foreach (var root in Roots)
        {
            if (string.Equals(candidate, root, PathComparison))
            {
                return true;
            }

            var prefix = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
            if (candidate.StartsWith(prefix, PathComparison))
            {
                return !ThroughSymlinkOutside(candidate, root);
            }
        }

        return false;
    }

    /// <summary>
    /// A path textually inside a root can still lead outside it through a symbolic link on the way
    /// (root/link → /etc). Walks the existing part of the path and refuses if any link resolves
    /// outside the root.
    /// </summary>
    private static bool ThroughSymlinkOutside(string candidate, string root)
    {
        var current = new DirectoryInfo(candidate);
        while (current is not null && !string.Equals(Normalize(current.FullName), root, PathComparison))
        {
            if (current.LinkTarget is not null)
            {
                var target = current.ResolveLinkTarget(returnFinalTarget: true)?.FullName;
                var prefix = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
                if (target is null || !(string.Equals(Normalize(target), root, PathComparison) || Normalize(target).StartsWith(prefix, PathComparison)))
                {
                    return true;
                }
            }

            current = current.Parent;
        }

        return false;
    }

    private static string Normalize(string path) =>
        path.Length > 1 && (path.EndsWith(Path.DirectorySeparatorChar) || path.EndsWith(Path.AltDirectorySeparatorChar)) && Path.GetPathRoot(path) != path
            ? path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            : path;
}

/// <summary>A tool was asked to read or write outside the server's workspace roots.</summary>
public sealed class OutsideWorkspaceException(string message) : Exception(message);
