using System.Text;
using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// The code that keeps links between entities (<see cref="FieldModel.References"/>) honest. It is the
/// same for every persistence provider except for the expression that looks a row up.
/// </summary>
public static class EntityLinks
{
    /// <summary>
    /// For Create and Update: a 400 for each link in the message whose target doesn't exist. An empty
    /// optional link isn't checked.
    /// </summary>
    /// <param name="isMissing">A C# condition: the target entity has no row with this id expression.</param>
    public static string TargetChecks(GenerationContext context, FeatureModel feature, EntityModel entity, string resultName, Func<EntityModel, string, string> isMissing)
    {
        var sb = new StringBuilder();
        foreach (var field in entity.Fields.Where(f => f.References is not null && !f.ReadOnly))
        {
            var target = All(context, feature).First(e => e.Name == field.References);
            var condition = field.Type.EndsWith('?')
                ? $"message.{field.Name} is not null && {isMissing(target, $"message.{field.Name}.Value")}"
                : isMissing(target, $"message.{field.Name}");
            AppendGuard(sb, condition, resultName, $"Error.Validation($\"{target.Name} '{{message.{field.Name}}}' was not found.\")");
        }

        return sb.ToString();
    }

    /// <summary>
    /// For Delete: a 409 while another entity still points at the row. Not needed for a soft-deleted
    /// entity, whose row stays.
    /// </summary>
    /// <param name="isUsed">A C# condition: this entity has a row whose field equals <c>message.Id</c>.</param>
    public static string UsageChecks(GenerationContext context, FeatureModel feature, EntityModel entity, string resultName, Func<EntityModel, FieldModel, string> isUsed)
    {
        var sb = new StringBuilder();
        if (!EntityBehaviours.IsSoftDeleted(entity))
        {
            foreach (var user in All(context, feature))
            {
                foreach (var field in user.Fields.Where(f => f.References == entity.Name))
                {
                    AppendGuard(sb, isUsed(user, field), resultName, $"Error.Conflict($\"{entity.Name} '{{message.Id}}' is still used by {user.Name}.\")");
                }
            }
        }

        return sb.ToString();
    }

    private static IEnumerable<EntityModel> All(GenerationContext context, FeatureModel feature) =>
        context.Entities.Count > 0 ? context.Entities.Select(e => e.Entity) : feature.Entities;

    internal static void AppendGuard(StringBuilder sb, string condition, string resultName, string error)
    {
        sb.AppendLine($"if ({condition})");
        sb.AppendLine("{");
        sb.AppendLine($"    return Result<{resultName}>.Failure({error});");
        sb.AppendLine("}");
        sb.AppendLine();
    }
}
