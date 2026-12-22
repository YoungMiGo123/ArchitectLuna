using System.Text;
using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// The entity code every persistence provider shares: the interfaces for common behaviour, the
/// stamping that fills them in, and the entity class itself. Plain C#, no provider types.
/// </summary>
public static class EntityFiles
{
    public static IReadOnlyList<GeneratedFile> Common(GenerationContext context)
    {
        var folder = $"{context.Domain.ProjectRoot}/Common";
        var ns = $"{context.Domain.RootNamespace}.Common";
        return new GeneratedFile[]
        {
            new($"{folder}/IEntity.cs",
                $$"""
                namespace {{ns}};

                /// <summary>Every stored entity: a Guid identity.</summary>
                public interface IEntity
                {
                    Guid Id { get; set; }
                }
                """),
            new($"{folder}/IAudit.cs",
                $$"""
                namespace {{ns}};

                /// <summary>Who created and last changed a row, and when. Filled in on save; don't set these by hand.</summary>
                public interface IAudit
                {
                    DateTime CreatedAt { get; set; }

                    string? CreatedBy { get; set; }

                    DateTime? UpdatedAt { get; set; }

                    string? UpdatedBy { get; set; }
                }
                """),
            new($"{folder}/ICorrelation.cs",
                $$"""
                namespace {{ns}};

                /// <summary>
                /// The correlation id of the request that last wrote the row, so a row can be traced back to
                /// that request's logs. Filled in on save.
                /// </summary>
                public interface ICorrelation
                {
                    string? CorrelationId { get; set; }
                }
                """),
            new($"{folder}/ISoftDelete.cs",
                $$"""
                namespace {{ns}};

                /// <summary>Deleting marks the row instead of removing it, and reads leave marked rows out.</summary>
                public interface ISoftDelete
                {
                    bool IsDeleted { get; set; }
                }
                """),
            new($"{folder}/EntityStamp.cs",
                $$"""
                namespace {{ns}};

                /// <summary>Fills in the common-behaviour properties an entity has. Called by the persistence layer on every save.</summary>
                public static class EntityStamp
                {
                    public static void Apply(object entity, bool created, DateTime utcNow, string? userId, string? correlationId)
                    {
                        if (entity is IAudit audit)
                        {
                            if (created)
                            {
                                audit.CreatedAt = utcNow;
                                audit.CreatedBy = userId;
                            }
                            else
                            {
                                audit.UpdatedAt = utcNow;
                                audit.UpdatedBy = userId;
                            }
                        }

                        if (entity is ICorrelation correlation)
                        {
                            correlation.CorrelationId = correlationId;
                        }
                    }
                }
                """),
        };
    }

    public static string RenderClass(GenerationContext context, string entityNamespace, EntityModel entity)
    {
        var behaviours = EntityBehaviours.Of(entity);
        var properties = new[] { ("Guid", "Id") }
            .Concat(entity.Fields.Select(f => (f.Type, f.Name)))
            .Concat(behaviours.SelectMany(b => b.Properties))
            .Select(p => $"    public {p.Item1} {p.Item2} {{ get; set; }}{Initializer(p.Item1, entity.Fields.FirstOrDefault(f => f.Name == p.Item2))}");

        var sb = new StringBuilder();
        sb.AppendLine($"using {context.Domain.RootNamespace}.Common;");
        sb.AppendLine();
        sb.AppendLine($"namespace {entityNamespace};");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {entity.Name} : {string.Join(", ", behaviours.Select(b => b.Interface).Prepend("IEntity"))}");
        sb.AppendLine("{");
        sb.AppendLine(string.Join(Environment.NewLine + Environment.NewLine, properties));
        sb.Append('}');
        return sb.ToString();
    }

    private static string Initializer(string type, FieldModel? field)
    {
        var value = (field is null ? null : FieldDefaults.InitialValue(field)) ?? (type == "string" ? "string.Empty" : null);
        return value is null ? string.Empty : $" = {value};";
    }
}
