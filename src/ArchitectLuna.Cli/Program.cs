using ArchitectLuna.Cli.Commands;
using Spectre.Console;
using Spectre.Console.Cli;

// Some hosting environments report an invalid (negative) terminal width, which makes Spectre's
// renderer silently emit nothing instead of falling back to a sane default. Force a width so
// output (including --help) is never silently swallowed.
if (AnsiConsole.Profile.Width <= 0)
{
    AnsiConsole.Profile.Width = 120;
}

var app = new CommandApp();
app.Configure(config =>
{
    config.SetApplicationName("architect-luna");

    config.AddBranch("new", newBranch =>
    {
        newBranch.AddCommand<NewApiCommand>("api");
    });

    config.AddBranch("add", addBranch =>
    {
        addBranch.AddCommand<AddFeatureCommand>("feature");
        addBranch.AddCommand<AddEntityCommand>("entity");
        addBranch.AddCommand<AddCrudCommand>("crud");
        addBranch.AddCommand<AddCommandCommand>("command");
        addBranch.AddCommand<AddQueryCommand>("query");
        addBranch.AddCommand<AddFieldCommand>("field");
    });

    config.AddBranch("sync", syncBranch =>
    {
        syncBranch.AddCommand<SyncEntityCommand>("entity");
    });

    config.AddBranch("update", updateBranch =>
    {
        updateBranch.AddCommand<UpdateEntityCommand>("entity");
    });

    config.AddBranch("config", configBranch =>
    {
        configBranch.AddCommand<ConfigSetCommand>("set");
    });

    config.AddCommand<GenerateCommand>("generate");

    config.AddCommand<ApplyCommand>("apply")
        .WithDescription("Build or update a whole solution from one spec file.")
        .WithExample("apply", "architect.yaml");

    config.AddBranch("spec", specBranch =>
    {
        specBranch.SetDescription("Work with solution spec files.");
        specBranch.AddCommand<SpecExportCommand>("export")
            .WithDescription("Write a spec file describing the current project.");
    });
});

return app.Run(args);
