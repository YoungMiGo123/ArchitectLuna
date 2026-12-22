using System.Text;
using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// The check Create and Update make for a <see cref="FieldModel.Unique"/> field. The database index is what
/// guarantees it (two requests can pass the check at once); the check gives a message that names the field.
/// </summary>
public static class UniqueFields
{
    /// <param name="anyRow">A C# condition: the entity has a row that matches this lambda.</param>
    public static string Checks(EntityModel entity, CommandKind kind, string resultName, Func<string, string> anyRow)
    {
        var sb = new StringBuilder();
        foreach (var field in entity.Fields.Where(f => f.Unique && !f.ReadOnly))
        {
            var hasValue = field.Type.EndsWith('?') ? $"message.{field.Name} is not null && " : string.Empty;
            var isAnotherRow = kind == CommandKind.Update ? "x.Id != message.Id && " : string.Empty;
            EntityLinks.AppendGuard(
                sb,
                hasValue + anyRow($"x => {isAnotherRow}x.{field.Name} == message.{field.Name}"),
                resultName,
                $"Error.Conflict(\"Another {entity.Name} already has this {field.Name}.\")");
        }

        return sb.ToString();
    }
}
