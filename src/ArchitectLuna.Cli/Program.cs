using ArchitectLuna.Cli.Commands;
using ArchitectLuna.Cli.Output;
using Spectre.Console;
using Spectre.Console.Cli;

// Some hosting environments report an invalid (negative) terminal width, which makes Spectre's
// renderer silently emit nothing instead of falling back to a sane default. Force a width so
// output (including --help) is never silently swallowed.
if (AnsiConsole.Profile.Width <= 0)
{
    AnsiConsole.Profile.Width = 120;
}

// Piped output (agents, scripts, logs) must not be wrapped: wrapping splits file paths in half.
if (Console.IsOutputRedirected)
{
    AnsiConsole.Profile.Width = 1000;
}

var app = new CommandApp();
app.Configure(config =>
{
    config.SetApplicationName("architect-luna");
    config.SetApplicationVersion(ToolVersion.Current);

    // Root help: the spec workflow first, for people and agents alike (docs/plans/008-ai-native-cli.md).
    config.AddExample("spec", "init", "billing.yaml", "--solution", "BillingService");
    config.AddExample("validate", "billing.yaml");
    config.AddExample("plan", "billing.yaml");
    config.AddExample("apply", "billing.yaml", "--output", "./out");
    config.AddExample("apply", "billing.yaml", "--json");
    config.AddExample("guide");

    // A bad command line exits 64, any other unexpected error 3 (ExitCodes); Spectre's default is -1 for both.
    config.SetExceptionHandler((exception, _) =>
    {
        if (exception is CommandAppException appException)
        {
            if (appException.Pretty is { } pretty)
            {
                AnsiConsole.Write(pretty);
            }
            else
            {
                AnsiConsole.MarkupLineInterpolated($"[red]Error: {exception.Message}[/]");
            }

            AnsiConsole.MarkupLine("Run 'architect-luna --help' (or '<command> --help') to see the commands and their options.");
            return ExitCodes.Usage;
        }

        AnsiConsole.WriteException(exception, ExceptionFormats.ShortenEverything);
        return ExitCodes.Failed;
    });

    // ----- The spec workflow: one file in, whole solution out -----
    config.AddCommand<ValidateCommand>("validate")
        .WithDescription("Check a spec file and the model it describes; writes nothing.")
        .WithExample("validate", "billing.yaml")
        .WithExample("validate", "billing.yaml", "--endpoints")
        .WithExample("validate", "billing.yaml", "--json");

    config.AddCommand<PlanCommand>("plan")
        .WithDescription("Dry run of apply: what it would create, change or delete, the endpoints, and whether it would stop. Writes nothing; exits with apply's exit code.")
        .WithExample("plan", "billing.yaml")
        .WithExample("plan", "billing.yaml", "--output", "./out", "--json")
        .WithExample("plan", "architect.yaml", "--allow-removals");

    config.AddCommand<ApplyCommand>("apply")
        .WithDescription("Build a whole solution from one spec file, or bring it up to date when the spec changes. Hand-written code in protected regions is kept; removals need --allow-removals.")
        .WithExample("apply", "billing.yaml")
        .WithExample("apply", "billing.yaml", "--output", "./out")
        .WithExample("apply", "architect.yaml", "--dry-run")
        .WithExample("apply", "architect.yaml", "--allow-removals")
        .WithExample("apply", "billing.yaml", "--json", "--no-format");

    config.AddBranch("spec", specBranch =>
    {
        specBranch.SetDescription("Create or export solution spec files.");
        specBranch.AddCommand<SpecInitCommand>("init")
            .WithDescription("Write a commented starter spec (and its JSON Schema, for editor autocomplete).")
            .WithExample("spec", "init")
            .WithExample("spec", "init", "billing.yaml", "--solution", "BillingService", "--persistence", "efcore-postgres");
        specBranch.AddCommand<SpecExportCommand>("export")
            .WithDescription("Write a spec file describing the current project (run inside a solution).")
            .WithExample("spec", "export")
            .WithExample("spec", "export", "architect.yaml", "--force");
    });

    config.AddBranch("packs", packsBranch =>
    {
        packsBranch.SetDescription("Packs: templates that replace built-in ones, fill hooks or add files (docs/packs.md).");
        packsBranch.AddCommand<PacksListCommand>("list")
            .WithDescription("List the packs this solution uses, what each one changes, and whether it matches .architect/packs.lock.")
            .WithExample("packs", "list");
        packsBranch.AddCommand<PacksUpdateCommand>("update")
            .WithDescription("Accept pack changes on purpose: re-read the packs (download URL packs again) and rewrite .architect/packs.lock.")
            .WithExample("packs", "update")
            .WithExample("packs", "update", "acme/house-rules");
        packsBranch.AddCommand<PacksCheckCommand>("check")
            .WithDescription("Check a pack before publishing it: it loads and layers over the built-in pack, its fixture specs validate and render, and its version fits the change since the version published before.")
            .WithExample("packs", "check", "./packs/luna-saga", "--spec", "./samples/shop.yaml")
            .WithExample("packs", "check", "./packs/luna-saga", "--previous", "nuget:luna-saga@1.0.0");
        packsBranch.AddCommand<PacksPackCommand>("pack")
            .WithDescription("Zip a pack folder into <id>-<version>.zip with its SHA-256, ready to share from a URL.")
            .WithExample("packs", "pack", "./packs/house-rules", "--output", "./dist");
    });

    config.AddCommand<SchemaCommand>("schema")
        .WithDescription("Print the JSON Schema for spec files, or write it with --output.")
        .WithExample("schema")
        .WithExample("schema", "--output", "architect-luna.spec.schema.json");

    config.AddCommand<GuideCommand>("guide")
        .WithDescription("Print the usage guide (Markdown): spec format, workflow, guardrails, exit codes. Written for people and AI agents.")
        .WithExample("guide");

    // ----- Step by step: build or change a solution one command at a time -----
    config.AddBranch("new", newBranch =>
    {
        newBranch.SetDescription("Scaffold a new, empty solution (the spec workflow does this for you in apply).");
        newBranch.AddCommand<NewApiCommand>("api")
            .WithDescription("Scaffold a new API solution with its .architect/model.yaml.")
            .WithExample("new", "api", "Billing")
            .WithExample("new", "api", "Billing", "--adapter", "wolverine", "--persistence", "efcore-postgres", "--architecture", "vertical-slice");
    });

    config.AddBranch("add", addBranch =>
    {
        addBranch.SetDescription("Add to the model of the solution in the current folder (then run generate).");
        addBranch.AddCommand<AddFeatureCommand>("feature")
            .WithDescription("Add a feature (a group of entities, commands and queries).")
            .WithExample("add", "feature", "Invoices");
        addBranch.AddCommand<AddEntityCommand>("entity")
            .WithDescription("Add an entity with full CRUD (Create, Update, Delete, GetById, paged GetAll).")
            .WithExample("add", "entity", "Invoices", "Invoice", "--field", "CustomerId:Guid", "--field", "AmountCents:long", "--rule", "AmountCents:GreaterThan(0)");
        addBranch.AddCommand<AddCrudCommand>("crud")
            .WithDescription("Synthesize CRUD for an existing entity.")
            .WithExample("add", "crud", "Invoices", "Invoice");
        addBranch.AddCommand<AddCommandCommand>("command")
            .WithDescription("Add a bespoke command (create, update or delete).")
            .WithExample("add", "command", "Invoices", "VoidInvoice", "--kind", "update", "--field", "Reason:string");
        addBranch.AddCommand<AddQueryCommand>("query")
            .WithDescription("Add a bespoke query.")
            .WithExample("add", "query", "Invoices", "SearchInvoices", "--param", "CustomerId:Guid");
        addBranch.AddCommand<AddFieldCommand>("field")
            .WithDescription("Add a field to an entity and regenerate everything that uses it.")
            .WithExample("add", "field", "Invoices", "Invoice", "DueDate:DateOnly");
    });

    config.AddBranch("sync", syncBranch =>
    {
        syncBranch.SetDescription("Bring generated code back in line with the model.");
        syncBranch.AddCommand<SyncEntityCommand>("entity")
            .WithDescription("Regenerate everything that depends on one entity.")
            .WithExample("sync", "entity", "Invoices", "Invoice");
    });

    config.AddBranch("update", updateBranch =>
    {
        updateBranch.SetDescription("Change elements of the model.");
        updateBranch.AddCommand<UpdateEntityCommand>("entity")
            .WithDescription("Change an entity's fields and regenerate.")
            .WithExample("update", "entity", "Invoices", "Invoice", "--add-field", "DueDate:DateOnly");
    });

    config.AddBranch("config", configBranch =>
    {
        configBranch.SetDescription("Change model settings.");
        configBranch.AddCommand<ConfigSetCommand>("set")
            .WithDescription("Set a model setting.")
            .WithExample("config", "set", "database.applyMode", "on-startup");
    });

    config.AddCommand<GenerateCommand>("generate")
        .WithDescription("Render the model (.architect/model.yaml) to C# files in the solution in the current folder.")
        .WithExample("generate");
});

return app.Run(args);
