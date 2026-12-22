using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/014, gap 2: a bespoke query's declared result reaches every generated type.</summary>
public sealed class QueryResultTests
{
    [Theory]
    [InlineData("mediator", ApiStyle.MinimalApi)]
    [InlineData("mediator", ApiStyle.Controllers)]
    [InlineData("wolverine", ApiStyle.MinimalApi)]
    [InlineData("wolverine", ApiStyle.Controllers)]
    public void PagedQueryOfAnEntity_IsTypedFromHandlerToOpenApi(string adapter, ApiStyle style)
    {
        var files = Generate(adapter, style, new QueryModel
        {
            Name = "InvoicesByCustomer",
            Params = { new ParamModel { Name = "CustomerId", Type = "Guid" } },
            Returns = "Invoice",
            ResultFields = { new ParamModel { Name = "Id", Type = "Guid" }, new ParamModel { Name = "AmountCents", Type = "long" } },
            IsCollection = true,
            IsPaged = true,
        });

        Assert.Contains("record InvoicesByCustomerQuery(Guid CustomerId, int Page = 1, int PageSize = 20)", Content(files, "InvoicesByCustomerQuery.cs"));
        Assert.Contains("record InvoicesByCustomerResult(Guid Id, long AmountCents)", Content(files, "InvoicesByCustomerResult.cs"));
        Assert.Contains("record InvoicesByCustomerResponse(Guid Id, long AmountCents)", Content(files, "InvoicesByCustomerResponse.cs"));
        Assert.Contains("new(result.Id, result.AmountCents)", Content(files, "InvoicesByCustomerMappings.cs"));
        Assert.Contains("Result<PagedResult<InvoicesByCustomerResult>>> Handle(", Content(files, "InvoicesByCustomerHandler.cs"));

        var http = Content(files, style == ApiStyle.Controllers ? "InvoicesController.cs" : "InvoicesByCustomerEndpoint.cs");
        Assert.Contains("ApiResponse<global::BillingService.Api.Responses.PagedResponse<InvoicesByCustomerResponse>>", http);
        Assert.Contains("invoices-by-customer/{customerId}", http);
        if (style == ApiStyle.Controllers)
        {
            // [FromQuery] on the whole message would leave CustomerId, which is in the route, empty.
            Assert.Contains("InvoicesByCustomer(Guid customerId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)", http);
            Assert.Contains("new InvoicesByCustomerQuery(customerId, page, pageSize)", http);
        }
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void CollectionQuery_ReturnsAList(string adapter)
    {
        var files = Generate(adapter, ApiStyle.Controllers, new QueryModel
        {
            Name = "FreeSlots",
            Params = { new ParamModel { Name = "Date", Type = "DateOnly" }, new ParamModel { Name = "Room", Type = "string" } },
            ResultFields = { new ParamModel { Name = "StartsAt", Type = "DateTimeOffset" } },
            IsCollection = true,
        });

        Assert.Contains("Result<IReadOnlyList<FreeSlotsResult>>> Handle(", Content(files, "FreeSlotsHandler.cs"));
        Assert.Contains("ApiResponse<IReadOnlyList<FreeSlotsResponse>>", Content(files, "InvoicesController.cs"));
        Assert.Contains("FreeSlots([FromQuery] FreeSlotsQuery query, CancellationToken cancellationToken)", Content(files, "InvoicesController.cs"));
    }

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => f.RelativePath.EndsWith("/" + name, StringComparison.Ordinal)).Content;

    private static IReadOnlyList<GeneratedFile> Generate(string adapter, ApiStyle style, QueryModel query)
    {
        var feature = GenerationTestHarness.InvoiceFeature();
        feature.Queries.Add(query);
        return GenerationTestHarness.GenerateFeature(GenerationTestHarness.CleanArchitectureContext(), adapter, "marten", feature, style);
    }
}
