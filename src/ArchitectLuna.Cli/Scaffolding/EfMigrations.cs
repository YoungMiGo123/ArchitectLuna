using System.Text.RegularExpressions;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Generation;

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

    /// <summary>
    /// Where an `apply` that couldn't add its migration leaves the migration's name, so that the next `apply`
    /// tries again even when the entities don't change any more (docs/plans/017, gap 2).
    /// </summary>
    public static string PendingMarker(string root) => Path.Combine(root, ".architect", "pending-migration");

    /// <summary>The name of a migration an earlier `apply` couldn't add, or null.</summary>
    public static string? Pending(string root)
    {
        var marker = PendingMarker(root);
        return File.Exists(marker) ? File.ReadAllText(marker).Trim() is { Length: > 0 } name ? name : "UpdateSchema" : null;
    }

    internal static MigrationResult? AddIfNeeded(string root, ArchitectModel model, IReadOnlyDictionary<string, string> before)
    {
        if (!model.Database.MigrationsProject || !MigrationsFiles.IsEfCore(model.Persistence))
        {
            return null;
        }

        var pending = Pending(root);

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
        if (existing.Count == 0 ? !hasEntities : changed.Count == 0 && pending is null)
        {
            return null;
        }

        // An entity renamed with renamedFrom: EF Core would drop its table and create an empty one. Told that the
        // snapshot's entity already has the new name, it renames the table, its keys and indexes instead (gap 13).
        var entityRenames = RenameEntitiesInSnapshot(folder, GenerationRunner.ContextFor(model).EntityTypeNamespace, EntityRenames(model));
        var name = changed.Count == 0 && pending is not null && !existing.Contains(pending) ? pending
            : entityRenames.Count == 1 && existing.Count > 0 ? Unique($"Rename{entityRenames[0].From}To{entityRenames[0].To}", existing)
            : MigrationName(model, before, changed, existing);
        var command = $"dotnet ef migrations add {name} --project {project}";
        var addOutput = string.Empty;
        try
        {
            SolutionScaffolder.RunDotnet(root, "tool", "restore");
            SolutionScaffolder.RunDotnet(root, "restore", MigrationsFiles.Csproj(model.SolutionName));
            SolutionScaffolder.RunDotnet(root, "build", MigrationsFiles.Csproj(model.SolutionName), "--no-restore", "-v", "quiet");
            if (existing.Count > 0 && !HasPendingChanges(root, project))
            {
                ClearPending(root);
                return null;
            }

            addOutput = SolutionScaffolder.RunDotnet(root, "ef", "migrations", "add", name, "--project", project, "--startup-project", project, "--no-build");
        }
        catch (InvalidOperationException ex)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PendingMarker(root))!);
            File.WriteAllText(PendingMarker(root), name + Environment.NewLine);
            var problem = ErrorsOnly(ex.Message).Replace(Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar, string.Empty, StringComparison.Ordinal);
            return new MigrationResult(null, false, problem,
                $"the entities changed, but the EF Core migration '{name}' could not be added, so the database won't follow the code yet. "
                + $"Fix the problem below, then run apply again (it adds the migration), or run: {command}\n{problem}");
        }

        ClearPending(root);

        var file = Directory.GetFiles(folder, $"*_{name}.cs").Single();
        var renames = model.Features.SelectMany(f => f.Entities).SelectMany(e => e.Fields)
            .Where(f => f.RenamedFrom is not null)
            .Select(f => (f.RenamedFrom!, f.Name))
            .ToList();
        if (renames.Count > 0)
        {
            File.WriteAllText(file, RenameColumns(File.ReadAllText(file), renames));
        }

        // Only when something changed: ReadAllText drops the byte order mark EF Core writes, and WriteAllText doesn't put it back.
        var scaffolded = File.ReadAllText(file);
        if (model.Persistence == PersistenceProvider.EfCorePostgres && ExclusionConstraints(scaffolded, model) is var withConstraints && withConstraints != scaffolded)
        {
            File.WriteAllText(file, withConstraints, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }

        var up = File.ReadAllText(file).Split("protected override void Down")[0];
        var drops = up.Contains(".DropColumn(", StringComparison.Ordinal) || up.Contains(".DropTable(", StringComparison.Ordinal);
        var losesData = drops || addOutput.Contains("may result in the loss of data", StringComparison.OrdinalIgnoreCase);
        return new MigrationResult(name, losesData, null, drops
            ? $"Added the EF Core migration '{name}'. It drops a table or column WITH ITS DATA: check it in {project}/Migrations before you run it."
            : losesData
                ? $"Added the EF Core migration '{name}'. EF Core says it may lose data (such as a narrower type): check it in {project}/Migrations before you run it."
                : $"Added the EF Core migration '{name}'. Apply it with: dotnet run --project {project}");
    }

    /// <summary>The entities of the model renamed with <c>renamedFrom</c>: (old name, new name).</summary>
    internal static IReadOnlyList<(string From, string To)> EntityRenames(ArchitectModel model) =>
        model.Features.SelectMany(f => f.Entities).Where(e => e.RenamedFrom is not null).Select(e => (e.RenamedFrom!, e.Name)).ToList();

    /// <summary>
    /// For each entity renamed with <c>renamedFrom</c> that the migrations' model snapshot still has under its old
    /// name (and not yet under its new one), changes that name in the snapshot, so the next `migrations add`
    /// compares the renamed entity with itself: EF Core then renames its table, primary key, indexes and the
    /// foreign keys to it, instead of dropping the table WITH ITS ROWS and creating an empty one (docs/plans/017,
    /// gap 13). The table keeps its old name in the snapshot, which is what the database has. Returns the renames
    /// it made; none once a rename's migration exists.
    /// </summary>
    public static IReadOnlyList<(string From, string To)> RenameEntitiesInSnapshot(string migrationsFolder, string? entityNamespace, IEnumerable<(string From, string To)> renames)
    {
        var snapshot = entityNamespace is null || !Directory.Exists(migrationsFolder)
            ? null
            : Directory.GetFiles(migrationsFolder, "*ModelSnapshot.cs").FirstOrDefault();
        if (snapshot is null)
        {
            return Array.Empty<(string, string)>();
        }

        var code = File.ReadAllText(snapshot);
        var done = new List<(string From, string To)>();
        foreach (var (from, to) in renames)
        {
            var oldName = $"\"{entityNamespace}.{from}\"";
            var newName = $"\"{entityNamespace}.{to}\"";
            if (code.Contains(oldName, StringComparison.Ordinal) && !code.Contains(newName, StringComparison.Ordinal))
            {
                code = code.Replace(oldName, newName, StringComparison.Ordinal);
                done.Add((from, to));
            }
        }

        if (done.Count > 0)
        {
            File.WriteAllText(snapshot, code);
        }

        return done;
    }

    /// <summary>
    /// EF Core can't tell a renamed property from a dropped one plus a new one, so its migration drops the
    /// column with its data and adds an empty one. For each field renamed with <c>renamedFrom</c>, this turns
    /// that drop and add (on the same table) into one <c>RenameColumn</c>, in Up and, reversed, in Down
    /// (docs/plans/017, gap 3). Code without such a pair comes back as it was.
    /// </summary>
    public static string RenameColumns(string migration, IEnumerable<(string From, string To)> renames)
    {
        const string Down = "protected override void Down";
        var parts = migration.Split(Down, 2);
        foreach (var (from, to) in renames)
        {
            parts[0] = RenameColumn(parts[0], from, to);
            if (parts.Length > 1)
            {
                parts[1] = RenameColumn(parts[1], to, from);
            }
        }

        return string.Join(Down, parts);
    }

    private static string RenameColumn(string code, string from, string to)
    {
        var drop = Regex.Match(
            code,
            @"(?<indent>[ \t]*)migrationBuilder\.DropColumn\(\s*name: """ + Regex.Escape(from) + @""",\s*table: ""(?<table>[^""]+)""(?<schema>,\s*schema: ""[^""]*"")?\s*\);[ \t]*\r?\n");
        if (!drop.Success)
        {
            return code;
        }

        var table = drop.Groups["table"].Value;
        var add = Regex.Match(
            code,
            @"[ \t]*migrationBuilder\.AddColumn<[^>]+>\(\s*name: """ + Regex.Escape(to) + @""",\s*table: """ + Regex.Escape(table) + @""",(?:[^;""]|""(?:[^""\\]|\\.)*"")*\);[ \t]*\r?\n(?:[ \t]*\r?\n)?");
        if (!add.Success)
        {
            return code;
        }

        var indent = drop.Groups["indent"].Value;
        var schema = drop.Groups["schema"].Success ? $",\n{indent}    schema: {drop.Groups["schema"].Value.Split(':', 2)[1].Trim()}" : string.Empty;
        var rename = $"{indent}migrationBuilder.RenameColumn(\n{indent}    name: \"{from}\",\n{indent}    table: \"{table}\"{schema},\n{indent}    newName: \"{to}\");\n";

        // Take out the later one first, so the earlier one's position still holds.
        return drop.Index > add.Index
            ? code.Remove(drop.Index, drop.Length).Insert(drop.Index, rename).Remove(add.Index, add.Length)
            : code.Remove(add.Index, add.Length).Remove(drop.Index, drop.Length).Insert(drop.Index, rename);
    }

    /// <summary>
    /// noOverlap on PostgreSQL (docs/plans/022). EF Core has no exclusion constraints, so the entity's configuration
    /// declares an index under the constraint's name (<c>EX_&lt;Table&gt;_NoOverlap</c>); a new rule, a changed group
    /// or a removed one then adds a migration. Here each CreateIndex of such an index becomes the SQL that adds
    /// the constraint (which brings its own index), each DropIndex drops the constraint, and a rename between
    /// the two variants (end taken or not) drops one and adds the other. Other code comes back as it was.
    /// </summary>
    public static string ExclusionConstraints(string migration, ArchitectModel model)
    {
        var name = $@"{NoOverlap.IndexPrefix}(?<table>\w+)_NoOverlap(?<taken>{NoOverlap.EndTakenSuffix})?";
        migration = Regex.Replace(
            migration,
            @"(?<indent>[ \t]*)migrationBuilder\.CreateIndex\(\s*name: ""(?<name>" + name + @")"",\s*table: ""(?<on>[^""]+)"",\s*columns: new\[\] \{ (?<columns>[^}]*) \}[^;]*?\);",
            m => Sql(m.Groups["indent"].Value, NoOverlap.ConstraintSql(
                m.Groups["on"].Value,
                m.Groups["name"].Value,
                m.Groups["columns"].Value.Split(',').Select(c => c.Trim().Trim('"')).ToList(),
                m.Groups["taken"].Success)));
        migration = Regex.Replace(
            migration,
            @"(?<indent>[ \t]*)migrationBuilder\.DropIndex\(\s*name: ""(?<name>" + name + @")"",\s*table: ""(?<on>[^""]+)""[^;]*?\);",
            m => Sql(m.Groups["indent"].Value, NoOverlap.DropConstraintSql(m.Groups["on"].Value, m.Groups["name"].Value)));
        return Regex.Replace(
            migration,
            @"(?<indent>[ \t]*)migrationBuilder\.RenameIndex\(\s*name: ""(?<old>" + name.Replace("<table>", "<oldTable>").Replace("<taken>", "<oldTaken>") + @")"",\s*table: ""(?<on>[^""]+)"",\s*newName: ""(?<new>" + name + @")""[^;]*?\);",
            m =>
            {
                // Same variant: only the table's name changed, and renaming the index renames the constraint.
                if (m.Groups["oldTaken"].Success == m.Groups["taken"].Success)
                {
                    return m.Value;
                }

                var entity = model.Features.SelectMany(f => f.Entities).FirstOrDefault(e => e.NoOverlap is not null && NoOverlap.IndexName(e) is var n && (n == m.Groups["new"].Value || n == m.Groups["old"].Value));
                if (entity is null)
                {
                    return m.Value;
                }

                var columns = NoOverlap.IndexColumns(entity.NoOverlap!);
                var indent = m.Groups["indent"].Value;
                return Sql(indent, NoOverlap.DropConstraintSql(m.Groups["on"].Value, m.Groups["old"].Value)) + "\n\n"
                    + Sql(indent, NoOverlap.ConstraintSql(m.Groups["on"].Value, m.Groups["new"].Value, columns, m.Groups["taken"].Success));
            });
    }

    /// <summary>A <c>migrationBuilder.Sql</c> call with the SQL in a raw string literal, at the indentation it replaces.</summary>
    private static string Sql(string indent, string sql)
    {
        var lines = sql.Replace("\r\n", "\n").TrimEnd().Split('\n').Select(l => l.Length == 0 ? l : indent + "    " + l);
        return $"{indent}migrationBuilder.Sql(\n{indent}    \"\"\"\"\n{string.Join("\n", lines)}\n{indent}    \"\"\"\");";
    }

    private static void ClearPending(string root)
    {
        if (File.Exists(PendingMarker(root)))
        {
            File.Delete(PendingMarker(root));
        }
    }

    /// <summary>
    /// A failed build's message holds the whole log, warnings twice. Keep the command line and each
    /// distinct error, so the reason is readable (docs/plans/017, gap 11).
    /// </summary>
    public static string ErrorsOnly(string message)
    {
        var lines = message.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var errors = lines.Where(l => l.Contains(" error ", StringComparison.Ordinal) || l.StartsWith("error", StringComparison.OrdinalIgnoreCase))
            .Select(l => System.Text.RegularExpressions.Regex.Replace(l, @"\s*\[[^\]]+\.csproj\]$", string.Empty))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (errors.Count == 0)
        {
            return message.Trim();
        }

        var first = lines[0].Contains("failed with exit code", StringComparison.Ordinal) ? lines[0] + "\n" : string.Empty;
        const int Cap = 20;
        var shown = string.Join("\n", errors.Take(Cap));
        return first + shown + (errors.Count > Cap ? $"\n... and {errors.Count - Cap} more error(s)." : string.Empty);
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
        return Unique(name, existing);
    }

    private static string Unique(string name, IReadOnlySet<string> existing)
    {
        var unique = name;
        for (var number = 2; existing.Contains(unique); number++)
        {
            unique = name + number;
        }

        return unique;
    }
}
