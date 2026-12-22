using BillingService.Api.Common;
using BillingService.Api.Responses;
using BillingService.Api.Results;
using BillingService.Application.Common.Results;
using BillingService.Application.Features.Invoices.SearchInvoices;
using BillingService.Application.Features.Invoices.SearchInvoices.Contracts;
using Mediator;


namespace BillingService.Api.Features.Invoices.SearchInvoices;

public sealed class SearchInvoicesEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/invoices/search-invoices/{customerId}", async (Guid customerId, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new SearchInvoicesQuery(customerId), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })

    .Produces<ApiResponse<SearchInvoicesResponse>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
