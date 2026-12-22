using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.CleanArchitecture;

/// <summary>
/// Plan 012: a feature in a module generates under Features/{Module}/{Feature}, routes under /api/{module}, one controller per route
/// group — and Wolverine integrates with the database when it has one.
/// </summary>
public sealed class ModuleGenerationTests
{
    private static FeatureModel BillingInvoices()
    {
        var feature = GenerationTestHarness.InvoiceFeature();
        return new FeatureModel
        {
            Name = feature.Name,
            Module = "Billing",
            Entities = feature.Entities,
            Commands = feature.Commands,
            Queries = feature.Queries,
        };
    }

    [Theory]
    [InlineData("mediator", "efcore-postgres", "Entities")]
    [InlineData("wolverine", "marten", "Documents")]
    [InlineData("mediator", "in-memory", "Entities")]
    public void ModuleCode_GoesUnderFeatures_GroupedByModule(string adapter, string persistence, string entityFolder)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), adapter, persistence, BillingInvoices(), ApiStyle.MinimalApi);

        var entity = GenerationTestHarness.ContentOf(files, $"src/BillingService.Domain/{entityFolder}/Invoice.cs");
        Assert.Contains($"namespace BillingService.Domain.{entityFolder};", entity);
        Assert.Contains("using BillingService.Domain.Common;", entity);

        var handler = GenerationTestHarness.ContentOf(files, "src/BillingService.Application/Features/Billing/Invoices/CreateInvoice/CreateInvoiceHandler.cs");
        Assert.Contains($"using BillingService.Domain.{entityFolder};", handler);
        Assert.Contains("namespace BillingService.Application.Features.Billing.Invoices.CreateInvoice;", handler);

        var endpoint = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Features/Billing/Invoices/CreateInvoice/CreateInvoiceEndpoint.cs");
        Assert.Contains("\"/api/billing/invoices\"", endpoint);
        Assert.Contains(".WithTags(\"Invoices\")", endpoint);
    }

    [Theory]
    [InlineData(null, "Features/Shows", "App.Features.Shows")]
    [InlineData("Shows", "Features/Shows", "App.Features.Shows")]
    [InlineData("Ticketing", "Features/Ticketing/Shows", "App.Features.Ticketing.Shows")]
    public void FeatureFolder_IsNestedUnderItsModule_ButNeverTwice(string? module, string folder, string rootNamespace) =>
        Assert.Equal(new ProjectTarget($"src/App/{folder}", rootNamespace), new ProjectTarget("src/App", "App").ForFeature(new FeatureModel { Name = "Shows", Module = module }));

    [Fact]
    public void EfCore_KeepsAModulesTablesInTheDefaultSchema_AndTheDbContextSeesEveryModule()
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), "wolverine", "efcore-postgres", BillingInvoices(), ApiStyle.MinimalApi);

        var configuration = GenerationTestHarness.ContentOf(files, "src/BillingService.Infrastructure/Configurations/InvoiceConfiguration.cs");
        Assert.DoesNotContain("ToTable", configuration);

        var dbContext = GenerationTestHarness.ContentOf(files, "src/BillingService.Infrastructure/BillingServiceDbContext.cs");
        Assert.Contains("using BillingService.Domain.Entities;", dbContext);
        Assert.Contains("DbSet<Invoice> Invoices", dbContext);
    }

    [Fact]
    public void FeatureWithoutModule_KeepsTodaysTableMapping()
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), "mediator", "efcore-postgres", GenerationTestHarness.InvoiceFeature(), ApiStyle.MinimalApi);

        Assert.DoesNotContain("ToTable", GenerationTestHarness.ContentOf(files, "src/BillingService.Infrastructure/Configurations/InvoiceConfiguration.cs"));
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Controllers_AreOnePerRouteGroup_WithOnlyThatGroupsActions(string adapter)
    {
        var feature = BillingInvoices();
        var lineItem = new EntityModel { Name = "LineItem", Fields = { new FieldModel { Name = "Quantity", Type = "int" } } };
        var (commands, queries) = CrudSynthesizer.SynthesizeCrud(lineItem);
        feature.Entities.Add(lineItem);
        feature.Commands.AddRange(commands);
        feature.Queries.AddRange(queries);

        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), adapter, "in-memory", feature, ApiStyle.Controllers);
        const string root = "src/BillingService.Api/Features/Billing/Invoices";
        Assert.Equal(
            new[] { $"{root}/InvoicesController.cs", $"{root}/LineItemsController.cs" },
            files.Select(f => f.RelativePath).Where(p => p.EndsWith("Controller.cs", StringComparison.Ordinal)).Order(StringComparer.Ordinal));

        var invoices = GenerationTestHarness.ContentOf(files, $"{root}/InvoicesController.cs");
        Assert.Contains("[Route(\"api/billing/[controller]\")]", invoices);
        Assert.Matches(@"public InvoicesController\((ISender sender|IMessageBus bus)\)", invoices);
        Assert.DoesNotContain("LineItem", invoices);

        var lineItems = GenerationTestHarness.ContentOf(files, $"{root}/LineItemsController.cs");
        Assert.Contains("namespace BillingService.Api.Features.Billing.Invoices;", lineItems);
        Assert.Contains("[Route(\"api/billing/invoices/[controller]\")]", lineItems);
        Assert.Contains("[HttpPut(\"{id}\")]", lineItems);
        Assert.Contains("public async Task<IActionResult> UpdateLineItem(", lineItems);
        Assert.DoesNotContain("CreateInvoice", lineItems.Replace("Billing.Invoices", string.Empty));

        var routes = HttpSurface.Controllers(files);
        Assert.Contains("PUT /api/billing/invoices/line-items/{id}", routes);
        Assert.Contains("POST /api/billing/invoices", routes);
        Assert.Equal(
            HttpSurface.MinimalApi(GenerationTestHarness.GenerateFeature(GenerationTestHarness.CleanArchitectureContext(), adapter, "in-memory", feature, ApiStyle.MinimalApi)),
            routes);
    }

    [Theory]
    [InlineData(PersistenceProvider.EfCorePostgres, "opts.PersistMessagesWithPostgresql(builder.Configuration.GetConnectionString(\"Default\") ?? throw")]
    [InlineData(PersistenceProvider.EfCoreSqlServer, "opts.PersistMessagesWithSqlServer(builder.Configuration.GetConnectionString(\"Default\") ?? throw")]
    public void Wolverine_WithEfCore_KeepsItsMessagesInTheDatabase_AndLeavesHandlersTheirOwnContext(PersistenceProvider persistence, string storageLine)
    {
        var program = ProgramCsBuilder.BuildProgramCs(GenerationTestHarness.CleanArchitectureContext(), "wolverine", persistence);

        Assert.Contains(storageLine, program);
        Assert.Contains("opts.UseEntityFrameworkCoreTransactions();", program);
        var handler = GenerationTestHarness.GenerateFeature(
                GenerationTestHarness.CleanArchitectureContext() with { MessagingIntegration = true }, "wolverine", "efcore-postgres", GenerationTestHarness.InvoiceFeature())
            .Single(f => f.RelativePath.EndsWith("/CreateInvoiceHandler.cs", StringComparison.Ordinal)).Content;
        Assert.Contains("[NonTransactional]", handler);
        // It only supports an injected DbContext and refuses to start with a factory (plan 013).
        Assert.DoesNotContain("AutoApplyTransactions", program);
    }

    [Fact]
    public void Wolverine_WithMarten_IntegratesTheStore()
    {
        var context = GenerationTestHarness.CleanArchitectureContext() with { MessagingIntegration = true };
        var registration = GenerationTestHarness.ContentOf(
            GenerationTestHarness.PersistenceSolutionFiles(context, "marten", BillingInvoices()),
            "src/BillingService.Infrastructure/PersistenceRegistration.cs");

        Assert.Contains(".IntegrateWithWolverine(integration => integration.MessageStorageSchemaName = \"wolverine\")", registration);
        Assert.Contains("using Wolverine.Marten;", registration);
        Assert.Contains("options.RegisterDocumentType<Invoice>();", registration);
        Assert.DoesNotContain("DatabaseSchemaName", registration);
        Assert.DoesNotContain("AutoApplyTransactions", ProgramCsBuilder.BuildProgramCs(context, "wolverine", PersistenceProvider.Marten));
    }

    [Theory]
    [InlineData(PersistenceProvider.InMemory)]
    [InlineData(PersistenceProvider.None)]
    public void Wolverine_WithoutADatabase_AndMediator_GetNoDatabaseIntegration(PersistenceProvider persistence)
    {
        Assert.DoesNotContain("PersistMessagesWith", ProgramCsBuilder.BuildProgramCs(GenerationTestHarness.CleanArchitectureContext(), "wolverine", persistence));
        Assert.DoesNotContain("AutoApplyTransactions", ProgramCsBuilder.BuildProgramCs(GenerationTestHarness.CleanArchitectureContext(), "mediator", PersistenceProvider.EfCorePostgres));
    }
}
