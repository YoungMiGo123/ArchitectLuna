namespace ArchitectLuna.Core.Spec;

/// <summary>One key a spec mapping accepts, with the description editors show on hover.</summary>
public sealed record SpecKey(string Name, string Description, bool Required = false);

/// <summary>
/// The single definition of what a spec file may contain: every mapping's keys and what they
/// mean. <see cref="SpecLoader"/> takes its allowed keys from here and <see cref="SpecSchema"/>
/// builds the JSON Schema from here (plus <see cref="SpecVocabulary"/> for option values), so the
/// loader and the schema cannot drift apart (docs/plans/008-ai-native-cli.md, decision 1).
/// </summary>
public static class SpecDefinition
{
    public static readonly IReadOnlyList<SpecKey> Root = new SpecKey[]
    {
        new("solution", "Name of the solution, its projects and root namespace. A C# name such as BillingService. Fixed once the solution is created.", Required: true),
        new("adapter", "How requests reach handlers: 'mediator' (Mediator library, ISender) or 'wolverine' (Wolverine message bus). Fixed once the solution is created."),
        new("persistence", "Where entities are stored: 'in-memory' (no database), 'efcore-postgres', 'efcore-sqlserver', 'marten' (PostgreSQL documents) or 'none' (handlers only). Fixed once the solution is created."),
        new("architecture", "'clean-architecture' (Api, Application, Domain and Infrastructure projects) or 'vertical-slice' (one Api project with a folder per feature). Fixed once the solution is created."),
        new("apiStyle", "'minimal-api' (endpoint mapping) or 'controllers' (ASP.NET Core controllers). Both expose the same routes. Fixed once the solution is created."),
        new("apiVersion", "The version in every route: 1 gives /api/v1/... . 'none' leaves it out. Default: 1 for a new solution; an existing one keeps what it has. Changing it moves every route."),
        new("framework", "Target framework of the generated projects. The matching .NET SDK must be installed. Fixed once the solution is created."),
        new("solutionFormat", "Solution file format: 'slnx' (new XML format) or 'sln' (classic). Fixed once the solution is created."),
        new("database", "Database settings. Can change on an existing solution."),
        new("include", "Files or folders inside the spec's folder that hold more features, one feature per file. A folder means every *.yaml/*.yml file beneath it."),
        new("features", "The solution's features. Each feature is a group of entities, commands and queries that share a route prefix and a folder."),
        new("packs", "Packs that change what is generated: templates that replace built-in ones, fill hooks or add files. Each is a folder (relative to the spec, read fresh on every apply) or comes from a store: an https address, a git repository, a NuGet feed, S3 or Azure Blob Storage. Pinned in .architect/packs.lock."),
    };

    public static readonly IReadOnlyList<SpecKey> Pack = new SpecKey[]
    {
        new("source", "Where the pack comes from: a folder, relative to the spec (../packs/house-rules) or absolute; or an address whose scheme picks the store: https://host/acme-saga-1.2.0.zip, git+https://host/org/repo.git (also git+ssh://, git+file://), nuget:Acme.Packs.Saga, s3://bucket/key.zip, azblob://account/container/blob.zip. Sign-in comes from the environment, never the spec (docs/packs.md).", Required: true),
        new("sha256", "For a downloaded file (https, NuGet, S3, Azure Blob): the SHA-256 it must have (what 'architect-luna packs pack' prints). A different file stops apply before anything is written."),
        new("options", "Values for the pack's options, e.g. { auditing: true }. Each must be one the pack declares."),
        new("ref", "Git: the tag, branch or commit to use (default: the repository's default branch). The lock records the exact commit."),
        new("version", "NuGet: the package version (1.2.0, exact) or a range (1.*, [1.0,2.0)). The lock records the exact version."),
        new("feed", "NuGet: the feed: an address (https://.../index.json), the name of a source in nuget.config, or a folder. Default: nuget.org."),
        new("path", "The pack's folder inside what is fetched: a repository, an archive or a package (e.g. packs/saga)."),
    };

    public static readonly IReadOnlyList<SpecKey> Database = new SpecKey[]
    {
        new("applyMode", "When database schema changes are applied: 'manual' (you run migrations), 'on-generate' (the CLI applies them after generating, EF Core only, best effort) or 'on-startup' (the app applies them when it starts)."),
    };

    public static readonly IReadOnlyList<SpecKey> Feature = new SpecKey[]
    {
        new("module", "Module (bounded context) the feature belongs to, a C# name such as Billing. Its code goes under Features/<module>/ and its routes under /api/v1/<module-in-kebab-case>/. Leave it out for no module."),
        new("name", "Feature name, a plural C# name such as Invoices. The first entity's routes are /api/v1/<feature-in-kebab-case>.", Required: true),
        new("entities", "Entities in this feature. Each one gets full CRUD: Create, Update, Delete, GetById and a paged GetAll, with validators, endpoints and persistence."),
        new("commands", "Bespoke commands beyond CRUD (CRUD comes from the entities). Each gets a handler, validator and endpoint."),
        new("queries", "Bespoke queries beyond CRUD. Each gets a handler and a GET endpoint."),
    };

    public static readonly IReadOnlyList<SpecKey> Entity = new SpecKey[]
    {
        new("name", "Entity name, a singular C# name such as Invoice. An Id (Guid) is added automatically.", Required: true),
        new("fields", "The entity's fields. Shorthand 'Name: Type', or the long form with name, type, values, default, rules, readOnly, references, unique, index and renamedFrom."),
        new("behaviours", "Common behaviour the entity implements: 'audit' (IAudit: created/updated at and by), 'correlation' (ICorrelation: the request that last wrote the row), 'softDelete' (ISoftDelete: DELETE marks the row and reads leave it out). Default: [audit, correlation]. Use [] for none."),
        new("renamedFrom", "The entity's previous name, to rename it and keep its rows: the migration renames the table (and its keys and indexes) instead of dropping it. Rename it within its feature, and change references to it in the same apply. Harmless to leave in once applied."),
        new("noOverlap", "Two rows' periods may not overlap, such as two bookings of one machine: { from: StartsAt, to: EndsAt, per: MachineId }. Create and Update answer 409 and say which row overlaps; the database guarantees it under load too. Soft-deleted rows don't count."),
    };

    /// <summary>The keys of an entity's <c>noOverlap</c>.</summary>
    public static readonly IReadOnlyList<SpecKey> NoOverlap = new SpecKey[]
    {
        new("from", "The field the period starts at: a required DateOnly, DateTime or DateTimeOffset.", Required: true),
        new("to", "The field the period ends at, of the same type. Optional (DateOnly? and the like) means an empty end is no end. Create and Update answer 400 when it is before 'from'.", Required: true),
        new("per", "The field that groups rows, such as MachineId: only rows with the same value can clash. Leave it out to compare every row."),
        new("endTaken", "true when the end itself is taken, so a booking until the 5th and one from the 5th clash. Default: false, so back-to-back periods are fine."),
    };

    public static readonly IReadOnlyList<SpecKey> Field = new SpecKey[]
    {
        new("name", "Field name, a C# name such as AmountCents.", Required: true),
        new("type", "C# type, e.g. string, int, long, decimal, bool, Guid, DateTime, DateOnly. Add ? for optional (string?). 'enum' (or 'enum?') with 'values' makes a C# enum named <Entity><Field>, such as MachineStatus; other fields and query params can use that name as their type.", Required: true),
        new("values", "The names an enum field can have, e.g. [Available, Rented, Retired]. Stored, sent and accepted as text; anything else answers 400."),
        new("default", "The value when a create or bespoke request leaves the field out; a readOnly field starts with it. For string, bool, int, long, decimal, double and enum. A CRUD update must still send the field (400)."),
        new("rules", "FluentValidation rules, e.g. GreaterThan(0), MaximumLength(3), EmailAddress(). Quote a rule that contains a comma: \"InclusiveBetween(1, 10)\"."),
    };

    /// <summary>An entity's field: what any field has, plus what only makes sense on stored data.</summary>
    public static readonly IReadOnlyList<SpecKey> EntityField = Field.Concat(new SpecKey[]
    {
        new("readOnly", "true for a field only your own command handlers set, such as CancelledAt. It is stored and returned by GetById and GetAll, but Create and Update don't accept it. Default: false."),
        new("references", "The entity this Guid is the id of, such as Customer. Create and Update answer 400 when it doesn't exist, EF Core gets a foreign key, and the entity's list takes it as a filter (?customerId=)."),
        new("unique", "true when no two rows may have the same value, such as a serial number. Create and Update answer 409 for a duplicate, and the database gets a unique index. Empty values and soft-deleted rows don't count. Default: false."),
        new("index", "true for a field you search or sort by, such as a date or a status: the database gets a (non-unique) index on it. A unique field already has one. Default: false."),
        new("renamedFrom", "The field's previous name, to rename it and keep its data: the migration renames the column instead of dropping it. Keep the same type for the rename. Harmless to leave in once applied."),
    }).ToList();

    public static readonly IReadOnlyList<SpecKey> Command = new SpecKey[]
    {
        new("name", "Command name, a C# verb phrase such as VoidInvoice.", Required: true),
        new("kind", "'create' (POST), 'update' (PUT, gets an Id) 'delete' (DELETE, gets an Id, takes no fields) or 'action' (POST for something that stores nothing, such as a price quote: answers 200 with 'returns', and no Location). Default: create."),
        new("fields", "The command's input fields, in the same forms as entity fields."),
        new("returns", "What the command returns: an entity's name (its Id and fields), or a list of fields ('Name: Type'). Leave it out and it returns the Id. A create's result needs an Id, for its Location; a delete returns nothing."),
        new("collection", "true when the command returns a list of 'returns'. Not for a create. Default: false."),
        new("route", "Explicit route, e.g. /api/invoices/{id}/void. Under /api it gets the apiVersion too, unless it has one. Leave it out to have one inferred."),
    };

    public static readonly IReadOnlyList<SpecKey> Query = new SpecKey[]
    {
        new("name", "Query name, such as SearchInvoices.", Required: true),
        new("params", "Query parameters ('Name: Type', or the long form with name, type and rules). Bound from the query string, or the route for an inferred {id}."),
        new("returns", "What the query returns: an entity's name (its Id and fields), or a list of fields ('Name: Type'). Leave it out and the result repeats the parameters."),
        new("collection", "true when the query returns a list of 'returns'. Default: false."),
        new("paged", "true when it returns one page of a list. Adds page and pageSize to the query string, like GetAll. Default: false."),
        new("route", "Explicit route, e.g. /api/invoices/search. Under /api it gets the apiVersion too, unless it has one. Leave it out to have one inferred."),
    };

    public static readonly IReadOnlyList<SpecKey> Param = new SpecKey[]
    {
        new("name", "Parameter name, a C# name such as CustomerId.", Required: true),
        new("type", "C# type of the parameter, e.g. Guid, string, int.", Required: true),
        new("rules", "FluentValidation rules, as on a field. A rule can compare parameters: GreaterThan(x => x.StartDate). A broken one answers 400."),
    };

    public static readonly IReadOnlyList<SpecKey> ResultField = new SpecKey[]
    {
        new("name", "Name of the returned field, a C# name such as TotalCents.", Required: true),
        new("type", "C# type of the returned field, e.g. Guid, string, int.", Required: true),
    };

    /// <summary>Common C# types offered for autocomplete. Any C# type is accepted.</summary>
    public static readonly IReadOnlyList<string> CommonTypes = new[]
    {
        "string", "int", "long", "decimal", "double", "bool", "Guid", "DateTime", "DateTimeOffset", "DateOnly", "TimeOnly", "TimeSpan", "enum",
        "string?", "int?", "long?", "decimal?", "double?", "bool?", "Guid?", "DateTime?", "DateTimeOffset?", "DateOnly?", "TimeOnly?", "enum?",
    };

    /// <summary>
    /// Every type name that compiles in a generated solution without anybody adding code. The one list to
    /// extend when the tool learns a new type; anything else gets an <c>unknown-type</c> warning.
    /// </summary>
    public static readonly IReadOnlySet<string> KnownTypes = CommonTypes.Select(t => t.TrimEnd('?')).Concat(new[]
    {
        "byte", "sbyte", "short", "ushort", "uint", "ulong", "float", "char", "object", "Uri", "Version", "Half", "Int128", "UInt128",
        "List", "IList", "IReadOnlyList", "ICollection", "IReadOnlyCollection", "IEnumerable", "HashSet", "Dictionary", "IDictionary", "IReadOnlyDictionary",
    }).ToHashSet(StringComparer.Ordinal);

    /// <summary>FluentValidation's own rules and options; anything else gets an <c>unknown-rule</c> warning.</summary>
    public static readonly IReadOnlySet<string> KnownRules = new HashSet<string>(StringComparer.Ordinal)
    {
        "NotEmpty", "NotNull", "Empty", "Null", "Equal", "NotEqual", "Length", "MinimumLength", "MaximumLength", "Matches", "EmailAddress", "CreditCard",
        "GreaterThan", "GreaterThanOrEqualTo", "LessThan", "LessThanOrEqualTo", "InclusiveBetween", "ExclusiveBetween", "PrecisionScale",
        "IsInEnum", "IsEnumName", "Must", "MustAsync", "Custom", "CustomAsync", "ChildRules", "SetValidator", "SetAsyncValidator", "SetInheritanceValidator", "ForEach",
        "When", "WhenAsync", "Unless", "UnlessAsync", "DependentRules", "Cascade", "Configure",
        "WithMessage", "WithName", "WithErrorCode", "WithSeverity", "WithState", "OverridePropertyName",
    };

    /// <summary>Rules that take no arguments, so a spec may leave off their brackets (<c>NotEmpty</c>).</summary>
    public static readonly IReadOnlySet<string> RulesWithoutArguments = new HashSet<string>(StringComparer.Ordinal)
    {
        "NotEmpty", "NotNull", "Empty", "Null", "EmailAddress", "CreditCard", "IsInEnum",
    };

    /// <summary>FluentValidation rule examples offered for autocomplete. Any rule expression is accepted.</summary>
    public static readonly IReadOnlyList<string> RuleExamples = new[]
    {
        "NotEmpty()", "GreaterThan(0)", "GreaterThanOrEqualTo(0)", "LessThan(100)", "MaximumLength(200)", "MinimumLength(2)",
        "Length(3)", "EmailAddress()", "InclusiveBetween(1, 10)", "Matches(\"^[A-Z]{3}$\")",
    };

    public static string[] Names(IReadOnlyList<SpecKey> keys) => keys.Select(k => k.Name).ToArray();
}
