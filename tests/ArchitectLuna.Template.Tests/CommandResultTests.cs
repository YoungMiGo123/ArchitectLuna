using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/015, gap 2: a bespoke command's declared result reaches every generated type.</summary>
public sealed class CommandResultTests
{
    public static TheoryData<string, string> Combinations => new()
    {
        { "mediator", "minimal-api" }, { "mediator", "controllers" }, { "wolverine", "minimal-api" }, { "wolverine", "controllers" },
    };

    [Theory]
    [MemberData(nameof(Combinations))]
    public void TheDeclaredResult_IsTypedFromHandlerToOpenApi(string adapter, string apiStyle)
    {
        var files = Generate(adapter, apiStyle);

        Assert.Contains("record ExtendBookingResult(DateOnly EndsOn, decimal Total)", Content(files, "ExtendBookingResult.cs"));
        Assert.Contains("record ExtendBookingResponse(DateOnly EndsOn, decimal Total)", Content(files, "ExtendBookingResponse.cs"));
        Assert.Contains("new(result.EndsOn, result.Total)", Content(files, "ExtendBookingMappings.cs"));

        Assert.Contains("record OpenBookingResult(Guid Id, Guid CustomerId, DateOnly EndsOn)", Content(files, "OpenBookingResult.cs"));

        Assert.Contains("Result<IReadOnlyList<SplitBookingResult>>> Handle(", Content(files, "SplitBookingHandler.cs"));

        var http = Http(files);
        Assert.Contains("ApiResponse<ExtendBookingResponse>", http);
        Assert.Contains("ApiResponse<IReadOnlyList<SplitBookingResponse>>", http);
        Assert.Contains("value => value.Select(item => item.ToResponse()).ToList()", http);
        Assert.Contains("/open-booking/{value.Id}\"", http);
        if (adapter == "wolverine")
        {
            Assert.Contains("InvokeAsync<Result<IReadOnlyList<SplitBookingResult>>>", http);
        }
    }

    [Theory]
    [MemberData(nameof(Combinations))]
    public void WithoutReturns_TheResultIsStillTheId(string adapter, string apiStyle)
    {
        var files = Generate(adapter, apiStyle);
        Assert.Contains("record CloseBookingResult(Guid Id)", Content(files, "CloseBookingResult.cs"));
        Assert.Contains("record CloseBookingResponse(Guid Id)", Content(files, "CloseBookingResponse.cs"));
    }

    /// <summary>docs/plans/015, gap 18: a command that stores nothing has no new resource to point at.</summary>
    [Theory]
    [MemberData(nameof(Combinations))]
    public void AnAction_AnswersOk_WithoutALocation(string adapter, string apiStyle)
    {
        var files = GenerationRunner.Produce(GenerationTestHarness.ModelFrom($$"""
            solution: Rentals
            adapter: {{adapter}}
            apiStyle: {{apiStyle}}
            features:
              - name: Quotes
                commands:
                  - name: QuoteBooking
                    kind: action
                    fields: [Days: int]
                    returns: [Total: decimal]
            """));

        var http = Http(files);
        Assert.Contains(apiStyle == "controllers" ? "[HttpPost]" : "MapPost(\"/api/v1/quotes\"", http);
        Assert.Contains(apiStyle == "controllers" ? "result.ToOkActionResponse(value => value.ToResponse())" : "result.ToOkResponse(value => value.ToResponse())", http);
        Assert.Contains(apiStyle == "controllers" ? "typeof(ApiResponse<QuoteBookingResponse>), StatusCodes.Status200OK" : "Produces<ApiResponse<QuoteBookingResponse>>(StatusCodes.Status200OK)", http);
        Assert.DoesNotContain("201", http);
        Assert.DoesNotContain("value.Id", http);
        Assert.DoesNotContain("Guid id", http);
        Assert.Contains("record QuoteBookingRequest(int Days)", Content(files, "QuoteBookingRequest.cs"));
        Assert.Contains("ToCommand(this QuoteBookingRequest request)", Content(files, "QuoteBookingMappings.cs"));
    }

    private static string Http(IReadOnlyList<GeneratedFile> files) =>
        string.Concat(files.Where(f => f.RelativePath.EndsWith("Endpoint.cs", StringComparison.Ordinal) || f.RelativePath.EndsWith("Controller.cs", StringComparison.Ordinal)).Select(f => f.Content));

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => f.RelativePath.EndsWith("/" + name, StringComparison.Ordinal)).Content;

    private static IReadOnlyList<GeneratedFile> Generate(string adapter, string apiStyle) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom($$"""
            solution: Rentals
            adapter: {{adapter}}
            apiStyle: {{apiStyle}}
            features:
              - name: Bookings
                entities:
                  - name: Booking
                    fields: [CustomerId: Guid, EndsOn: DateOnly]
                commands:
                  - name: OpenBooking
                    fields: [CustomerId: Guid]
                    returns: Booking
                  - name: ExtendBooking
                    kind: update
                    fields: [Days: int]
                    returns: [EndsOn: DateOnly, Total: decimal]
                  - name: SplitBooking
                    kind: update
                    returns: Booking
                    collection: true
                  - name: CloseBooking
                    kind: update
            """));
}
