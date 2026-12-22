using Xunit;
using ArchitectLuna.Adapters.Mediator;
using ArchitectLuna.Adapters.Wolverine;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Persistence.EfCore;
using ArchitectLuna.Persistence.InMemory;
using ArchitectLuna.Persistence.Marten;

namespace ArchitectLuna.Template.Tests.Infrastructure;

/// <summary>
/// In-memory generation harness for the template/snapshot tier: adapters return
/// <see cref="GeneratedFile"/> records and every foundation builder is a pure function, so the
/// full generated output of a model can be asserted on without any file or process I/O — this
/// whole tier runs in milliseconds, unlike the E2E tier which does real `dotnet build`s.
/// </summary>
public static class GenerationTestHarness
{
    public const string SolutionName = "BillingService";

    public static GenerationContext VerticalSliceContext() =>
        GenerationContext.ForVerticalSlice(SolutionName, $"src/{SolutionName}.Api");

    public static GenerationContext CleanArchitectureContext() =>
        GenerationContext.ForCleanArchitecture(
            SolutionName,
            $"src/{SolutionName}.Api",
            $"src/{SolutionName}.Application",
            $"src/{SolutionName}.Domain",
            $"src/{SolutionName}.Infrastructure");

    public static IPersistenceGenerator Persistence(string name) => name switch
    {
        "none" => new NullPersistenceGenerator(),
        "in-memory" => new InMemoryPersistenceGenerator(),
        "efcore-postgres" => new EfCorePersistenceGenerator(EfCoreProviderKind.Postgres),
        "efcore-sqlserver" => new EfCorePersistenceGenerator(EfCoreProviderKind.SqlServer),
        "marten" => new MartenPersistenceGenerator(),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    public static IFrameworkAdapter Adapter(string name, IPersistenceGenerator persistence) => name switch
    {
        "mediator" => new MediatorAdapter(persistence),
        "wolverine" => new WolverineAdapter(persistence),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    /// <summary>The requirement docs' canonical example: an Invoices feature with an Invoice entity and its synthesized CRUD.</summary>
    public static FeatureModel InvoiceFeature()
    {
        var entity = new EntityModel
        {
            Name = "Invoice",
            Fields = new List<FieldModel>
            {
                new() { Name = "CustomerId", Type = "Guid" },
                new() { Name = "AmountCents", Type = "long", Rules = { "GreaterThan(0)" } },
                new() { Name = "Currency", Type = "string", Rules = { "MaximumLength(3)" } },
            },
        };

        var (commands, queries) = CrudSynthesizer.SynthesizeCrud(entity);
        var feature = new FeatureModel { Name = "Invoices", Entities = { entity } };
        feature.Commands.AddRange(commands);
        feature.Queries.AddRange(queries);
        return feature;
    }

    /// <summary>Everything one `generate` run would write for the feature: entity persistence + all slices + solution persistence.</summary>
    public static IReadOnlyList<GeneratedFile> GenerateFeature(
        GenerationContext context, string adapterName, string persistenceName, FeatureModel feature, ApiStyle apiStyle = ApiStyle.MinimalApi, DatabaseApplyMode applyMode = DatabaseApplyMode.OnStartup)
    {
        var persistence = Persistence(persistenceName);
        var adapter = Adapter(adapterName, persistence);

        var files = new List<GeneratedFile>();
        foreach (var entity in feature.Entities)
        {
            files.AddRange(persistence.GenerateEntityPersistence(context, feature, entity));
        }

        foreach (var command in feature.Commands)
        {
            files.AddRange(adapter.GenerateCommand(context, feature, command, apiStyle));
        }

        foreach (var query in feature.Queries)
        {
            files.AddRange(adapter.GenerateQuery(context, feature, query, apiStyle));
        }

        var references = feature.Entities.Select(e => new EntityReference(feature, e)).ToList();
        files.AddRange(persistence.GenerateSolutionPersistence(context, references, applyMode));

        // Like GenerationRunner: a controller shell comes back once per operation in its route
        // group, with identical content — keep one. A differing duplicate would be a bug.
        foreach (var group in files.GroupBy(f => f.RelativePath).Where(g => g.Count() > 1))
        {
            if (group.Select(f => f.Content).Distinct().Count() > 1)
            {
                throw new InvalidOperationException($"'{group.Key}' was generated more than once with different content.");
            }
        }

        return files.DistinctBy(f => f.RelativePath).ToList();
    }

    /// <summary>
    /// The persistence provider's solution-level files (AddPersistence registration, schema
    /// initializer, DB health check) as they'd be emitted by `generate` for the given entities.
    /// </summary>
    public static IReadOnlyList<GeneratedFile> PersistenceSolutionFiles(GenerationContext context, string persistenceName, FeatureModel feature, DatabaseApplyMode applyMode = DatabaseApplyMode.OnStartup)
    {
        var references = feature.Entities.Select(e => new EntityReference(feature, e)).ToList();
        return Persistence(persistenceName).GenerateSolutionPersistence(context, references, applyMode);
    }

    public static string ContentOf(IReadOnlyList<GeneratedFile> files, string relativePath)
    {
        var file = files.SingleOrDefault(f => f.RelativePath == relativePath);
        if (file is null)
        {
            var available = string.Join("\n  ", files.Select(f => f.RelativePath).OrderBy(p => p));
            throw new Xunit.Sdk.XunitException($"Expected generated file '{relativePath}' but it was not produced. Generated files:\n  {available}");
        }

        return file.Content;
    }

    /// <summary>
    /// The URL ASP.NET serves for a controller action: the shell's <c>[Route("...")]</c> with
    /// <c>[controller]</c> expanded through the generated kebab-case transformer, combined with the
    /// action's own <c>[HttpX("...")]</c> segment (a leading "/" on the action overrides the prefix).
    /// Returned as "VERB /route".
    /// </summary>
    public static string ControllerRoute(IReadOnlyList<GeneratedFile> files, string controllerFolder, string operation)
    {
        var group = controllerFolder.TrimEnd('/').Split('/')[^1];
        var shell = ContentOf(files, $"{controllerFolder}/{group}Controller.cs");
        var template = System.Text.RegularExpressions.Regex.Match(shell, @"\[Route\(""([^""]+)""\)\]").Groups[1].Value;
        var baseRoute = "/" + template.Replace("[controller]", ArchitectLuna.Core.Naming.NamingConventions.ToKebabCase(group));

        var action = ContentOf(files, $"{controllerFolder}/{operation}.cs");
        var match = System.Text.RegularExpressions.Regex.Match(action, @"\[Http(Get|Post|Put|Delete)(?:\(""([^""]*)""\))?\]");
        Assert.True(match.Success, $"no HTTP attribute in {operation}");
        var segment = match.Groups[2].Value;
        var route = segment.StartsWith('/') ? segment : segment.Length == 0 ? baseRoute : $"{baseRoute}/{segment}";
        return $"{match.Groups[1].Value.ToUpperInvariant()} {route}";
    }
}
