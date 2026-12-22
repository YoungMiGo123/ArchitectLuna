namespace ArchitectLuna.Core.Generation;

/// <summary>One project's file root and C# root namespace.</summary>
public sealed record ProjectTarget(string ProjectRoot, string RootNamespace)
{
    /// <summary>
    /// The part of this project a module's code goes in: <c>Modules/{module}</c> with namespace
    /// <c>{RootNamespace}.Modules.{module}</c>, or this target unchanged when there is no module
    /// (so module-less models generate exactly what they always did). Shared foundation code
    /// (Common, Results, Persistence abstractions) always stays on the unscoped target.
    /// </summary>
    public ProjectTarget ForModule(string? module) =>
        module is null ? this : new ProjectTarget($"{ProjectRoot}/Modules/{module}", $"{RootNamespace}.Modules.{module}");
}
