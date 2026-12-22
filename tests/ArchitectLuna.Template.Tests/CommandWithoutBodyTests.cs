using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/014, gap 9: a command with nothing to send doesn't ask for a request body.</summary>
public sealed class CommandWithoutBodyTests
{
    public static TheoryData<string, string> Combinations => new()
    {
        { "mediator", "minimal-api" }, { "mediator", "controllers" }, { "wolverine", "minimal-api" }, { "wolverine", "controllers" },
    };

    [Theory]
    [MemberData(nameof(Combinations))]
    public void NothingIsBoundFromTheBody(string adapter, string apiStyle)
    {
        var files = Generate(adapter, apiStyle);

        foreach (var name in new[] { "CancelOrder", "PurgeOrders" })
        {
            Assert.DoesNotContain(files, f => f.RelativePath.EndsWith($"/{name}Request.cs", StringComparison.Ordinal));
            Assert.DoesNotContain("ToCommand", Content(files, $"{name}Mappings.cs"));
            Assert.Contains("ToResponse", Content(files, $"{name}Mappings.cs"));
        }

        var http = string.Concat(files.Where(f => f.RelativePath.EndsWith("Endpoint.cs", StringComparison.Ordinal) || f.RelativePath.EndsWith("Controller.cs", StringComparison.Ordinal)).Select(f => f.Content));
        Assert.DoesNotContain("CancelOrderRequest", http);
        Assert.DoesNotContain("PurgeOrdersRequest", http);
        Assert.Contains("new CancelOrderCommand(id)", http);
        Assert.Contains("new PurgeOrdersCommand()", http);

        // The id is still validated; a command with no fields at all has nothing to validate.
        Assert.Contains("RuleFor(x => x.Id).NotEmpty();", Content(files, "CancelOrderValidator.cs"));
        Assert.DoesNotContain(files, f => f.RelativePath.EndsWith("/PurgeOrdersValidator.cs", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Combinations))]
    public void ACommandWithFields_StillHasItsBody(string adapter, string apiStyle)
    {
        var files = Generate(adapter, apiStyle);
        Assert.Contains("RescheduleOrderRequest(DateTimeOffset StartTime)", Content(files, "RescheduleOrderRequest.cs"));
        Assert.Contains("CreateOrderRequest(", Content(files, "CreateOrderRequest.cs"));
    }

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => f.RelativePath.EndsWith("/" + name, StringComparison.Ordinal)).Content;

    private static IReadOnlyList<GeneratedFile> Generate(string adapter, string apiStyle) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom($$"""
            solution: Shop
            adapter: {{adapter}}
            apiStyle: {{apiStyle}}
            features:
              - name: Orders
                entities:
                  - name: Order
                    fields: [Reference: string]
                commands:
                  - name: CancelOrder
                    kind: update
                    route: /api/orders/{id}/cancel
                  - name: RescheduleOrder
                    kind: update
                    route: /api/orders/{id}/reschedule
                    fields: [StartTime: DateTimeOffset]
                  - name: PurgeOrders
            """));
}
