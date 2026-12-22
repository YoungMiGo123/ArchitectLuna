using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.CleanArchitecture;

/// <summary>
/// Plan 008: a feature in a module generates under Modules/{Module}/ of every project with its own
/// namespaces, routes under /api/{module}, a database schema per module, one controller per route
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
    public void ModuleCode_GoesUnderModulesFolders_WithModuleNamespaces(string adapter, string persistence, string entityFolder)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), adapter, persistence, BillingInvoices(), ApiStyle.MinimalApi);

        var entity = GenerationTestHarness.ContentOf(files, $"src/BillingService.Domain/Modules/Billing/{entityFolder}/Invoice.cs");
        Assert.Contains($"namespace BillingService.Domain.Modules.Billing.{entityFolder};", entity);
        Assert.Contains("using BillingService.Domain.Common;", entity);

        var handler = GenerationTestHarness.ContentOf(files, "src/BillingService.Application/Modules/Billing/Features/Invoices/CreateInvoice/CreateInvoiceHandler.cs");
        Assert.Contains($"using BillingService.Domain.Modules.Billing.{entityFolder};", handler);
        Assert.Contains("namespace BillingService.Application.Modules.Billing.Features.Invoices.CreateInvoice;", handler);

        var endpoint = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Modules/Billing/Features/Invoices/CreateInvoice/CreateInvoiceEndpoint.cs");
        Assert.Contains("\"/api/billing/invoices\"", endpoint);
        Assert.Contains(".WithTags(\"Invoices\")", endpoint);
    }

    [Fact]
    public void EfCore_PutsAModulesTablesInItsOwnSchema_AndTheDbContextSeesEveryModule()
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.CleanArchitectureContext(), "wolverine", "efcore-postgres", BillingInvoices(), ApiStyle.MinimalApi);

        var configuration = GenerationTestHarness.ContentOf(files, "src/BillingService.Infrastructure/Modules/Billing/Configurations/InvoiceConfiguration.cs");
        Assert.Contains("builder.ToTable(\"Invoices\", \"billing\");", configuration);

        var dbContext = GenerationTestHarness.ContentOf(files, "src/BillingService.Infrastructure/BillingServiceDbContext.cs");
        Assert.Contains("using BillingService.Domain.Modules.Billing.Entities;", dbContext);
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
        var controllers = files.Where(f => f.RelativePath.Contains("/Controllers/", StringComparison.Ordinal)).Select(f => f.RelativePath).OrderBy(p => p).ToList();

        const string root = "src/BillingService.Api/Modules/Billing/Controllers";
        Assert.Equal(
            new[]
            {
                $"{root}/Invoices/CreateInvoice.cs", $"{root}/Invoices/DeleteInvoice.cs", $"{root}/Invoices/GetAllInvoices.cs",
                $"{root}/Invoices/GetInvoiceById.cs", $"{root}/Invoices/InvoicesController.cs", $"{root}/Invoices/UpdateInvoice.cs",
                $"{root}/LineItems/CreateLineItem.cs", $"{root}/LineItems/DeleteLineItem.cs", $"{root}/LineItems/GetAllLineItems.cs",
                $"{root}/LineItems/GetLineItemById.cs", $"{root}/LineItems/LineItemsController.cs", $"{root}/LineItems/UpdateLineItem.cs",
            },
            controllers);

        var lineItemAction = GenerationTestHarness.ContentOf(files, $"{root}/LineItems/UpdateLineItem.cs");
        Assert.Contains("namespace BillingService.Api.Modules.Billing.Controllers;", lineItemAction);
        Assert.Contains("public sealed partial class LineItemsController", lineItemAction);
        Assert.Contains("[HttpPut(\"{id}\")]", lineItemAction);
        Assert.Contains("[Route(\"api/billing/invoices/[controller]\")]", GenerationTestHarness.ContentOf(files, $"{root}/LineItems/LineItemsController.cs"));
        Assert.Equal("PUT /api/billing/invoices/line-items/{id}", GenerationTestHarness.ControllerRoute(files, $"{root}/LineItems", "UpdateLineItem"));
        Assert.Equal("POST /api/billing/invoices", GenerationTestHarness.ControllerRoute(files, $"{root}/Invoices", "CreateInvoice"));

        var shell = GenerationTestHarness.ContentOf(files, $"{root}/Invoices/InvoicesController.cs");
        Assert.Contains("[Route(\"api/billing/[controller]\")]", shell);
        Assert.Matches(@"partial class InvoicesController\((ISender sender|IMessageBus bus)\) : ControllerBase", shell);
        Assert.Contains("public async Task<IActionResult> UpdateLineItem(", lineItemAction);
    }

    [Theory]
    [InlineData(PersistenceProvider.EfCorePostgres, "opts.PersistMessagesWithPostgresql(builder.Configuration.GetConnectionString(\"Default\")!, \"wolverine\");")]
    [InlineData(PersistenceProvider.EfCoreSqlServer, "opts.PersistMessagesWithSqlServer(builder.Configuration.GetConnectionString(\"Default\")!, \"wolverine\");")]
    public void Wolverine_WithEfCore_KeepsItsMessagesInTheDatabase_AndWrapsHandlersInTransactions(PersistenceProvider persistence, string storageLine)
    {
        var program = ProgramCsBuilder.BuildProgramCs(GenerationTestHarness.CleanArchitectureContext(), "wolverine", persistence);

        Assert.Contains(storageLine, program);
        Assert.Contains("opts.UseEntityFrameworkCoreTransactions();", program);
        Assert.Contains("opts.Policies.AutoApplyTransactions();", program);
    }

    [Fact]
    public void Wolverine_WithMarten_IntegratesTheStore()
    {
        var context = GenerationTestHarness.CleanArchitectureContext() with { MessagingIntegration = true };
        var registration = GenerationTestHarness.ContentOf(
            GenerationTestHarness.PersistenceSolutionFiles(context, "marten", BillingInvoices()),
            "src/BillingService.Infrastructure/PersistenceRegistration.cs");

        Assert.Contains(".IntegrateWithWolverine()", registration);
        Assert.Contains("using Wolverine.Marten;", registration);
        Assert.Contains("options.Schema.For<Invoice>().DatabaseSchemaName(\"billing\");", registration);
        Assert.Contains("opts.Policies.AutoApplyTransactions();", ProgramCsBuilder.BuildProgramCs(context, "wolverine", PersistenceProvider.Marten));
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
