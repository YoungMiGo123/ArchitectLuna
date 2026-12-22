using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Orders.GetAllOrders;
using ShopApi.Features.Orders.GetAllOrders.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Orders.GetAllOrders;

[ApiController]
public sealed class GetAllOrdersController : ControllerBase
{
    [HttpGet("/api/orders")]
    [ProducesResponseType(typeof(ApiResponse<ShopApi.Responses.PagedResponse<GetAllOrdersResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] GetAllOrdersQuery query, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return result.ToOkActionResponse(value => new ShopApi.Responses.PagedResponse<GetAllOrdersResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

}
