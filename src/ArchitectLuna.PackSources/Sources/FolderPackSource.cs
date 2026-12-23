namespace ArchitectLuna.PackSources.Sources;

/// <summary>
/// A pack folder on this machine, relative to the spec (or the solution root) or absolute. Read fresh on
/// every run, so a team can edit a template, apply and build with no publish step.
/// </summary>
public sealed class FolderPackSource : IPackSource
{
    public string Name => "folder";

    public IReadOnlyCollection<string> Settings { get; } = Array.Empty<string>();

    public bool Handles(string source) => PackSourceRegistry.IsFolder(source);

    public PackFetch Fetch(PackSourceRequest request, CancellationToken cancellationToken) =>
        new PackFetch.Directory(Path.GetFullPath(Path.Combine(request.BaseDirectory, request.Source)));
}
