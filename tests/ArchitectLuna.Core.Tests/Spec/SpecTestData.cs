using ArchitectLuna.Core.Spec;

namespace ArchitectLuna.Core.Tests.Spec;

internal static class SpecTestData
{
    /// <summary>The CLI's real values, written out here because Core tests can't see its registries.</summary>
    public static readonly SpecVocabulary Vocabulary = new(
        Adapter: new SpecOption(new[] { "mediator", "wolverine" }, "mediator"),
        Persistence: new SpecOption(new[] { "none", "in-memory", "efcore-postgres", "efcore-sqlserver", "marten" }, "in-memory"),
        Framework: new SpecOption(new[] { "net10.0", "net11.0" }, "net10.0"),
        SolutionFormat: new SpecOption(new[] { "slnx", "sln" }, "slnx"));

    public const string Billing = """
        solution: BillingService
        adapter: wolverine
        persistence: efcore-postgres
        architecture: vertical-slice
        apiStyle: controllers
        framework: net10.0
        solutionFormat: sln
        database:
          applyMode: on-startup
        features:
          - name: Invoices
            entities:
              - name: Invoice
                fields:
                  - CustomerId: Guid
                  - name: AmountCents
                    type: long
                    rules: [GreaterThan(0)]
                  - "Currency:string"
              - name: LineItem
                fields:
                  - Description: string
            commands:
              - name: VoidInvoice
                kind: update
                fields: [Reason: string]
                route: /api/invoices/{id}/void
            queries:
              - name: SearchInvoices
                params:
                  - CustomerId: Guid
          - name: Customers
            entities:
              - name: Customer
                fields:
                  - Name: string
                  - name: Email
                    type: string
                    rules:
                      - EmailAddress()
        """;

    public static SolutionSpec Load(string yaml)
    {
        var result = SpecLoader.Load(yaml, Vocabulary);
        Xunit.Assert.True(result.Success, string.Join("\n", result.Errors));
        return result.Spec!;
    }
}
