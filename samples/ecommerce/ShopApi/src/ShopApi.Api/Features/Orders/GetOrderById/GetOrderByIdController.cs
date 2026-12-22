using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Orders.GetOrderById;
using ShopApi.Features.Orders.GetOrderById.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Orders.GetOrderById;

[ApiController]
public sealed class GetOrderByIdController : ControllerBase
{
    [HttpGet("/api/orders/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetOrderByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetOrderByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
