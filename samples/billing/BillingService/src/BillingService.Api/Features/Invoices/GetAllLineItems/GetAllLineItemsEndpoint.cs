using BillingService.Api.Common;
using BillingService.Api.Responses;
using BillingService.Api.Results;
using BillingService.Application.Common.Results;
using BillingService.Application.Features.Invoices.GetAllLineItems;
using BillingService.Application.Features.Invoices.GetAllLineItems.Contracts;
using Mediator;


namespace BillingService.Api.Features.Invoices.GetAllLineItems;

public sealed class GetAllLineItemsEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/invoices/line-items", async ([AsParameters] GetAllLineItemsQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new BillingService.Api.Responses.PagedResponse<GetAllLineItemsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })

    .Produces<ApiResponse<BillingService.Api.Responses.PagedResponse<GetAllLineItemsResponse>>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
