using System.Text;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// The code that keeps an entity's <see cref="EntityModel.NoOverlap"/> periods apart (docs/plans/021-no-overlapping-periods.md).
/// Create and Update check for a row that overlaps and answer 409 naming it; each provider then makes the check
/// hold under load: an exclusion constraint (EF Core on PostgreSQL), a lock held until the save commits (SQL
/// Server, Marten) or a process-wide lock (in-memory).
/// </summary>
public static class NoOverlap
{
    /// <summary>
    /// For Create and Update: a 400 when the period ends before it starts, then a 409 when another row's period
    /// overlaps this one. Empty for an entity without the rule.
    /// </summary>
    /// <param name="firstRow">C# for the first row matching a lambda, or null: <c>x =&gt; ...</c>.</param>
    public static string Checks(EntityModel entity, CommandKind kind, string resultName, Func<string, string> firstRow)
    {
        if (entity.NoOverlap is not { } rule || kind is not (CommandKind.Create or CommandKind.Update))
        {
            return string.Empty;
        }

        var from = entity.Fields.First(f => f.Name == rule.From);
        var to = entity.Fields.First(f => f.Name == rule.To);
        var openEnded = to.Type.EndsWith('?');
        // [from, to) touches [to, ...) without overlapping it; [from, to] takes its end too.
        var before = rule.EndTaken ? "<=" : "<";
        var sb = new StringBuilder();

        // [from, to) can't be empty or backwards; [from, to] can be one moment.
        var backwards = $"message.{to.Name} {(rule.EndTaken ? "<" : "<=")} message.{from.Name}";
        EntityLinks.AppendGuard(
            sb,
            openEnded ? $"message.{to.Name} is not null && {backwards}" : backwards,
            resultName,
            $"Error.Validation(\"{to.Name} must be {(rule.EndTaken ? "on or after" : "after")} {from.Name}.\")");

        var end = $"message.{to.Name}";
        if (openEnded)
        {
            sb.AppendLine($"var overlapEnd = message.{to.Name} ?? {MaxValue(from.Type)};");
            end = "overlapEnd";
        }

        var conditions = new List<string>();
        if (rule.Per is not null)
        {
            conditions.Add($"x.{rule.Per} == message.{rule.Per}");
        }

        if (kind == CommandKind.Update)
        {
            conditions.Add("x.Id != message.Id");
        }

        conditions.Add($"x.{from.Name} {before} {end}");
        conditions.Add(openEnded ? $"(x.{to.Name} == null || message.{from.Name} {before} x.{to.Name})" : $"message.{from.Name} {before} x.{to.Name}");
        sb.AppendLine($"var overlapping = {firstRow($"x => {string.Join(" && ", conditions)}")};");
        sb.AppendLine("if (overlapping is not null)");
        sb.AppendLine("{");
        var shownEnd = openEnded ? $"{{overlapping.{to.Name}?.ToString(\"O\") ?? \"no end\"}}" : $"{{overlapping.{to.Name}:O}}";
        var per = rule.Per is null ? string.Empty : $" for the same {rule.Per}";
        sb.AppendLine($"    return Result<{resultName}>.Failure(Error.Conflict($\"{entity.Name} '{{overlapping.Id}}' already takes {{overlapping.{from.Name}:O}} to {shownEnd}{per}, which overlaps this one.\"));");
        sb.AppendLine("}");
        sb.AppendLine();
        return sb.ToString();
    }

    /// <summary>The key a lock is taken on: the entity, and the value rows are grouped by.</summary>
    public static string LockKey(EntityModel entity) =>
        entity.NoOverlap?.Per is { } per ? $"$\"{entity.Name}:{{message.{per}}}\"" : $"\"{entity.Name}\"";

    /// <summary>
    /// EF Core on PostgreSQL: the index the exclusion constraint takes the place of. EF Core has no exclusion
    /// constraints, so this index is what makes a change to the rule add a migration; <c>apply</c> then turns
    /// the index into the constraint in that migration (<see cref="ConstraintSql"/>).
    /// </summary>
    public static string IndexName(EntityModel entity) =>
        $"{IndexPrefix}{NamingConventions.Pluralize(entity.Name)}_NoOverlap{(entity.NoOverlap!.EndTaken ? EndTakenSuffix : string.Empty)}";

    public const string IndexPrefix = "EX_";

    public const string EndTakenSuffix = "EndTaken";

    /// <summary>The columns of <see cref="IndexName"/>: the group, then from and to.</summary>
    public static IReadOnlyList<string> IndexColumns(NoOverlapModel rule) =>
        (rule.Per is null ? Array.Empty<string>() : new[] { rule.Per }).Concat(new[] { rule.From, rule.To }).ToList();

    /// <summary>
    /// PostgreSQL that adds the exclusion constraint, from the table and the index's columns (the group, if
    /// any, then from and to). It finds the column type (date, timestamp, timestamptz) and whether the table
    /// has soft-deleted rows itself, refuses with a clear message when stored rows already break the rule,
    /// and runs in the migration's transaction, so a refusal changes nothing.
    /// </summary>
    public static string ConstraintSql(string table, string name, IReadOnlyList<string> columns, bool endTaken)
    {
        var (per, from, to) = columns.Count == 3 ? (columns[0], columns[1], columns[2]) : ((string?)null, columns[0], columns[1]);
        var bounds = endTaken ? "[]" : "[)";
        var same = per is null ? string.Empty : $" AND a.\"{per}\" = b.\"{per}\"";
        var group = per is null ? string.Empty : $"\"{per}\" WITH =, ";
        var forSame = per is null ? string.Empty : $" for the same {per}";
        return $$"""
            CREATE EXTENSION IF NOT EXISTS btree_gist;
            DO $noOverlap$
            DECLARE
                period text;
                live text := 'true';
                clash boolean;
            BEGIN
                SELECT CASE data_type WHEN 'date' THEN 'daterange' WHEN 'timestamp without time zone' THEN 'tsrange' ELSE 'tstzrange' END INTO period
                FROM information_schema.columns
                WHERE table_schema = current_schema() AND table_name = '{{table}}' AND column_name = '{{from}}';
                IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = current_schema() AND table_name = '{{table}}' AND column_name = 'IsDeleted') THEN
                    live := 'NOT "IsDeleted"';
                END IF;
                EXECUTE format('SELECT EXISTS (SELECT 1 FROM "{{table}}" WHERE "{{to}}" < "{{from}}" AND %s)', live) INTO clash;
                IF clash THEN
                    RAISE EXCEPTION '{{table}} has rows whose {{to}} is before their {{from}}, so the noOverlap rule can''t be added. Fix those rows, then run the migrations again.';
                END IF;
                EXECUTE format('SELECT EXISTS (SELECT 1 FROM "{{table}}" a JOIN "{{table}}" b ON a."Id" < b."Id"{{same.Replace("'", "''")}} AND %1$s(a."{{from}}", a."{{to}}", ''{{bounds}}'') && %1$s(b."{{from}}", b."{{to}}", ''{{bounds}}'') WHERE %2$s AND %3$s)',
                    period, replace(live, '"IsDeleted"', 'a."IsDeleted"'), replace(live, '"IsDeleted"', 'b."IsDeleted"')) INTO clash;
                IF clash THEN
                    RAISE EXCEPTION '{{table}} has rows whose {{from}} to {{to}} periods overlap{{forSame}}, so the noOverlap rule can''t be added. Change or delete those rows, then run the migrations again.';
                END IF;
                EXECUTE format('ALTER TABLE "{{table}}" ADD CONSTRAINT "{{name}}" EXCLUDE USING gist ({{group}}%s("{{from}}", "{{to}}", ''{{bounds}}'') WITH &&) WHERE (%s)', period, live);
            END
            $noOverlap$;
            """;
    }

    /// <summary>PostgreSQL that takes the exclusion constraint away again.</summary>
    public static string DropConstraintSql(string table, string name) =>
        $"ALTER TABLE \"{table}\" DROP CONSTRAINT IF EXISTS \"{name}\";";

    /// <summary>The end of a period with no end, in C#: the type's largest value (UTC for DateTime, which PostgreSQL needs).</summary>
    private static string MaxValue(string type) => type.TrimEnd('?') switch
    {
        "DateTime" => "DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc)",
        var t => $"{t}.MaxValue",
    };
}
