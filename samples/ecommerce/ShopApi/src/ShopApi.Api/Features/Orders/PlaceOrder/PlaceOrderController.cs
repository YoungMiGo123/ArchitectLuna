using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Orders.PlaceOrder;
using ShopApi.Features.Orders.PlaceOrder.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Orders.PlaceOrder;

[ApiController]
public sealed class PlaceOrderController : ControllerBase
{
    [HttpPost("/api/orders/place-order")]

    [ProducesResponseType(typeof(ApiResponse<PlaceOrderResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(PlaceOrderRequest request, IValidator<PlaceOrderCommand> validator, ISender sender, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await sender.Send(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/orders/place-order/{value.Id}", value => value.ToResponse());
    }

}
