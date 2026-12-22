using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Yaml;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// The C# enums behind fields of <c>type: enum</c> (<see cref="FieldModel.Values"/>). Each is called
/// <c>{Entity or command}{Field}</c>, such as MachineStatus; any other field or parameter can use that name as
/// its type. Generated code always writes the full name, so a feature or operation with the same name can't
/// get in the way.
/// </summary>
public static class EnumTypes
{
    public sealed record Declaration(string Name, string Owner, string Field, IReadOnlyList<string> Values);

    public static bool IsEnum(string type) => type.Trim() is "enum" or "enum?";

    /// <summary>Every enum the model declares, on an entity's field or a bespoke command's.</summary>
    public static IReadOnlyList<Declaration> DeclaredIn(ArchitectModel model) =>
        model.Features.SelectMany(f => f.Entities).Select(e => (Owner: e.Name, e.Fields))
            .Concat(model.Features.SelectMany(f => f.Commands).Where(c => c.EntityName is null).Select(c => (Owner: c.Name, c.Fields)))
            .SelectMany(x => x.Fields.Where(f => IsEnum(f.Type)).Select(f => new Declaration(x.Owner + f.Name, x.Owner, f.Name, f.Values ?? new List<string>())))
            .ToList();

    /// <summary>
    /// The model with every enum type written as the C# type to generate. A field that uses an enum by name
    /// gets its <see cref="FieldModel.Values"/> too, so generators can tell an enum by them.
    /// </summary>
    public static ArchitectModel Resolve(ArchitectModel model, string enumNamespace)
    {
        var values = DeclaredIn(model).ToDictionary(e => e.Name, e => e.Values.ToList(), StringComparer.Ordinal);

        // A deep copy that can't forget a model property.
        var resolved = ModelSerializer.Deserialize(ModelSerializer.Serialize(model));

        string NameOf(string type, string? owner, string field) => IsEnum(type) ? owner + field : type.Trim().TrimEnd('?');
        string CSharp(string name, string type) => $"global::{enumNamespace}.{name}{(type.TrimEnd().EndsWith('?') ? "?" : string.Empty)}";

        void ResolveFields(string owner, IEnumerable<FieldModel> fields)
        {
            foreach (var field in fields)
            {
                var name = NameOf(field.Type, owner, field.Name);
                if (values.TryGetValue(name, out var known))
                {
                    field.Type = CSharp(name, field.Type);
                    field.Values = known;
                }
            }
        }

        void ResolveParams(string? owner, IEnumerable<ParamModel> parameters)
        {
            foreach (var parameter in parameters)
            {
                var name = NameOf(parameter.Type, owner, parameter.Name);
                if (values.ContainsKey(name))
                {
                    parameter.Type = CSharp(name, parameter.Type);
                }
            }
        }

        foreach (var feature in resolved.Features)
        {
            foreach (var entity in feature.Entities)
            {
                ResolveFields(entity.Name, entity.Fields);
            }

            foreach (var command in feature.Commands)
            {
                ResolveFields(command.EntityName ?? command.Name, command.Fields);
            }

            foreach (var query in feature.Queries)
            {
                ResolveParams(null, query.Params);
                ResolveParams(query.EntityName ?? query.Returns, query.ResultFields);
            }
        }

        return resolved;
    }

    public static IReadOnlyList<GeneratedFile> Files(GenerationContext context, ArchitectModel model) =>
        DeclaredIn(model).Select(e => new GeneratedFile(
            $"{context.Domain.ProjectRoot}/Enums/{e.Name}.cs",
            $$"""
            using System.Text.Json.Serialization;

            namespace {{context.EnumNamespace}};

            /// <summary>
            /// The values of {{e.Owner}}.{{e.Field}}, sent and stored as text. They start at 1, so that a value
            /// someone left out (0) is an error instead of the first one.
            /// </summary>
            [JsonConverter(typeof(JsonStringEnumConverter<{{e.Name}}>))]
            public enum {{e.Name}}
            {
            {{string.Join("\n", e.Values.Select((v, i) => $"    {v}{(i == 0 ? " = 1" : string.Empty)},"))}}
            }
            """)).ToList();

    /// <summary>
    /// What a required enum field holds when nobody sets it: a new entity's read-only field, and rows and
    /// documents from before the field existed. Null for any other field.
    /// </summary>
    public static string? InitialValue(FieldModel field) =>
        field.Values is { Count: > 0 } values && !field.Type.EndsWith('?') ? $"{field.Type}.{values[0]}" : null;
}
