using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Orders.ListCustomerOrders;
using ShopApi.Features.Orders.ListCustomerOrders.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Orders.ListCustomerOrders;

[ApiController]
public sealed class ListCustomerOrdersController : ControllerBase
{
    [HttpGet("/api/orders/list-customer-orders/{customerId}")]
    [ProducesResponseType(typeof(ApiResponse<ListCustomerOrdersResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid customerId, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ListCustomerOrdersQuery(customerId), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
