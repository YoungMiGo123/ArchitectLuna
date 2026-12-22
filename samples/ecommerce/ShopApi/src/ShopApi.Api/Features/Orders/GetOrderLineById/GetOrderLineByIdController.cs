using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Orders.GetOrderLineById;
using ShopApi.Features.Orders.GetOrderLineById.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Orders.GetOrderLineById;

[ApiController]
public sealed class GetOrderLineByIdController : ControllerBase
{
    [HttpGet("/api/orders/order-lines/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetOrderLineByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetOrderLineByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
