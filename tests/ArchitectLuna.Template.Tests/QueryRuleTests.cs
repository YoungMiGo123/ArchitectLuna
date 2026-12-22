using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/015, gap 16: a query whose parameters have rules gets a validator, like a command.</summary>
public sealed class QueryRuleTests
{
    public static TheoryData<string, string> Combinations => new()
    {
        { "mediator", "minimal-api" }, { "mediator", "controllers" }, { "wolverine", "minimal-api" }, { "wolverine", "controllers" },
    };

    [Theory]
    [MemberData(nameof(Combinations))]
    public void RulesBecomeAValidator_AndAreDocumented(string adapter, string apiStyle)
    {
        var files = Generate(adapter, apiStyle, ", rules: [\"GreaterThan(x => x.StartDate)\"]");

        var validator = files.Single(f => f.RelativePath.EndsWith("/SearchAvailableValidator.cs", StringComparison.Ordinal)).Content;
        Assert.Contains("AbstractValidator<SearchAvailableQuery>", validator);
        Assert.Contains("RuleFor(x => x.StartDate).NotEmpty();", validator);
        Assert.Contains("RuleFor(x => x.EndDate).NotEmpty().GreaterThan(x => x.StartDate);", validator);
        Assert.Contains(apiStyle == "controllers" ? "typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest" : ".ProducesValidationProblem()", Http(files));
    }

    [Theory]
    [MemberData(nameof(Combinations))]
    public void WithoutRules_NothingIsAdded(string adapter, string apiStyle)
    {
        var files = Generate(adapter, apiStyle, "");
        Assert.DoesNotContain(files, f => f.RelativePath.EndsWith("Validator.cs", StringComparison.Ordinal));
        Assert.DoesNotContain("ValidationProblem", Http(files));
    }

    private static string Http(IReadOnlyList<GeneratedFile> files) =>
        files.Single(f => f.RelativePath.EndsWith("/SearchAvailableEndpoint.cs", StringComparison.Ordinal) || f.RelativePath.EndsWith("Controller.cs", StringComparison.Ordinal)).Content;

    private static IReadOnlyList<GeneratedFile> Generate(string adapter, string apiStyle, string rules) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom($$"""
            solution: Rentals
            adapter: {{adapter}}
            apiStyle: {{apiStyle}}
            features:
              - name: Equipment
                queries:
                  - name: SearchAvailable
                    params:
                      - StartDate: DateOnly
                      - { name: EndDate, type: DateOnly{{rules}} }
                    returns: [Name: string]
                    paged: true
            """));
}
