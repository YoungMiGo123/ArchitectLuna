using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>What happened to the EF Core migration a run needed. <see cref="Name"/> is null when it couldn't be added.</summary>
public sealed record MigrationResult(string? Name, bool LosesData, string? Problem, string Message);

/// <summary>
/// Adds an EF Core migration to the solution's Migrations project whenever a run changes the
/// entities, so the database can follow the code (docs/plans/015-migrations-project-and-rental-gaps.md).
/// Never touches a database.
/// </summary>
public static class EfMigrations
{
    /// <summary>The generated files the schema comes from, with their content. Empty for a solution this doesn't apply to.</summary>
    internal static IReadOnlyDictionary<string, string> ReadSchemaFiles(string root, ArchitectModel model)
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!model.Database.MigrationsProject || !MigrationsFiles.IsEfCore(model.Persistence))
        {
            return files;
        }

        // Domain and Infrastructure are the same folder in a vertical slice.
        var context = GenerationRunner.ContextFor(model);
        foreach (var project in new[] { context.Domain.ProjectRoot, context.Infrastructure.ProjectRoot }.Distinct())
        {
            var directory = Path.Combine(root, project);
            foreach (var path in Directory.Exists(directory) ? Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories) : [])
            {
                var relative = Path.GetRelativePath(directory, path).Replace('\\', '/');
                if (!relative.StartsWith("bin/", StringComparison.Ordinal) && !relative.StartsWith("obj/", StringComparison.Ordinal))
                {
                    files[path] = File.ReadAllText(path);
                }
            }
        }

        return files;
    }

    internal static MigrationResult? AddIfNeeded(string root, ArchitectModel model, IReadOnlyDictionary<string, string> before)
    {
        if (!model.Database.MigrationsProject || !MigrationsFiles.IsEfCore(model.Persistence))
        {
            return null;
        }

        var project = MigrationsFiles.ProjectRoot(model.SolutionName);
        var folder = Path.Combine(root, project, "Migrations");
        var existing = Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*_*.cs").Where(f => !f.EndsWith(".Designer.cs", StringComparison.Ordinal)).Select(f => Path.GetFileNameWithoutExtension(f)[15..]).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>();
        var after = ReadSchemaFiles(root, model);
        var changed = after.Where(f => !before.TryGetValue(f.Key, out var old) || old != f.Value).Select(f => f.Key)
            .Concat(before.Keys.Where(path => !after.ContainsKey(path)))
            .ToList();
        var hasEntities = model.Features.Any(f => f.Entities.Count > 0);
        if (existing.Count == 0 ? !hasEntities : changed.Count == 0)
        {
            return null;
        }

        var name = MigrationName(model, before, changed, existing);
        var command = $"dotnet ef migrations add {name} --project {project}";
        try
        {
            SolutionScaffolder.RunDotnet(root, "tool", "restore");
            SolutionScaffolder.RunDotnet(root, "restore", MigrationsFiles.Csproj(model.SolutionName));
            SolutionScaffolder.RunDotnet(root, "build", MigrationsFiles.Csproj(model.SolutionName), "--no-restore", "-v", "quiet");
            if (existing.Count > 0 && !HasPendingChanges(root, project))
            {
                return null;
            }

            SolutionScaffolder.RunDotnet(root, "ef", "migrations", "add", name, "--project", project, "--startup-project", project, "--no-build");
        }
        catch (InvalidOperationException ex)
        {
            return new MigrationResult(null, false, ex.Message, $"the entities changed, but the EF Core migration could not be added. Fix the problem below, then run: {command}\n{ex.Message}");
        }

        var up = File.ReadAllText(Directory.GetFiles(folder, $"*_{name}.cs").Single()).Split("protected override void Down")[0];
        var losesData = up.Contains(".DropColumn(", StringComparison.Ordinal) || up.Contains(".DropTable(", StringComparison.Ordinal);
        return new MigrationResult(name, losesData, null, losesData
            ? $"Added the EF Core migration '{name}'. It drops a table or column WITH ITS DATA: check it in {project}/Migrations before you run it."
            : $"Added the EF Core migration '{name}'. Apply it with: dotnet run --project {project}");
    }

    /// <summary>`has-pending-model-changes` exits with 1 when there are some, and also when it fails.</summary>
    private static bool HasPendingChanges(string root, string project)
    {
        try
        {
            SolutionScaffolder.RunDotnet(root, "ef", "migrations", "has-pending-model-changes", "--project", project, "--startup-project", project, "--no-build");
            return false;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Changes have been made to the model", StringComparison.Ordinal))
        {
            return true;
        }
    }

    /// <summary>Initial, then what changed: AddInvoice, UpdateOrder, or UpdateSchema for several. Numbered when taken.</summary>
    private static string MigrationName(ArchitectModel model, IReadOnlyDictionary<string, string> before, IReadOnlyList<string> changed, IReadOnlySet<string> existing)
    {
        var entities = model.Features.SelectMany(f => f.Entities).Select(e => e.Name).ToHashSet(StringComparer.Ordinal);
        var touched = changed.Where(path => entities.Contains(Path.GetFileNameWithoutExtension(path))).ToList();
        var name = existing.Count == 0 ? "Initial"
            : touched.Count != 1 ? "UpdateSchema"
            : (before.ContainsKey(touched[0]) ? "Update" : "Add") + Path.GetFileNameWithoutExtension(touched[0]);
        var unique = name;
        for (var number = 2; existing.Contains(unique); number++)
        {
            unique = name + number;
        }

        return unique;
    }
}
