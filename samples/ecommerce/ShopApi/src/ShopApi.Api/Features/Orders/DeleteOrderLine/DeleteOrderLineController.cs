using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Orders.DeleteOrderLine;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Orders.DeleteOrderLine;

[ApiController]
public sealed class DeleteOrderLineController : ControllerBase
{
    [HttpDelete("/api/orders/order-lines/{id}")]

    [ProducesResponseType(StatusCodes.Status204NoContent)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteOrderLineCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

}
